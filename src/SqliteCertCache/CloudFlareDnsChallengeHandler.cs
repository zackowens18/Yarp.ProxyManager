using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Configuration;

namespace Yarp.SqliteCertCache;

public class CloudFlareDnsChallengeHandler : IDnsChallengeHandler
{
    private HttpClient _httpClient;
    private IConfiguration _config;
    private const string getZonesUrl = "https://api.cloudflare.com/client/v4/zones";
    private const string listDnsRecordsTemplate = "https://api.cloudflare.com/client/v4/zones/{0}/dns_records";
    private const string updateDnsRecordTemplate = "https://api.cloudflare.com/client/v4/zones/{0}/dns_records/{1}";
    private const string createDnsRecordTempate = "https://api.cloudflare.com/client/v4//zones/{0}/dns_records";
    private const string deleteDnsRecordTemplate = "https://api.cloudflare.com/client/v4/zones/{0}/dns_records/{1}";
    private const string acmePrefix = "_acme-challenge";

    public CloudFlareDnsChallengeHandler(HttpClient httpClient, IConfiguration config)
    {
        _httpClient = httpClient;
        _config = config;

        var cloudFlareApiToken = _config["cloudflare-api-key"] 
            ?? throw new Exception("missing cloudflare-api-key configuration variable");

        _httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", cloudFlareApiToken);

    }
    public async Task AddTxtDnsRecord(string dnsText,string wildcardUrl)
    {
        (HttpClient cloudflareClient, string targetZoneId, DnsRecord? acmeDnsRecord) = await FindDnsZone(wildcardUrl);

        
        // Make a new record 
        var dnsRecordDataObject = new
        {
            name = $"{acmePrefix + wildcardUrl.Replace("*", string.Empty)}",
            ttl = 1,
            type = "TXT",
            comment = "Domain verification record",
            content = $"\"{dnsText}\""
        };
        var dnsRecordJson = JsonSerializer.Serialize(dnsRecordDataObject);
        var requestNewDnsRecordContent = new StringContent(dnsRecordJson, Encoding.UTF8, "application/json");
        var response = await cloudflareClient.PostAsync(string.Format(createDnsRecordTempate, targetZoneId), requestNewDnsRecordContent);
        if (!response.IsSuccessStatusCode)
        {
            throw new Exception($"Failed to create DNS records from cloudflare. status code: {response.StatusCode}");
        }
    }

    public async Task RemoveTxtDnsRecord(string dnsText, string wildcardUrl)
    {

        (HttpClient cloudflareClient, string targetZoneId, DnsRecord? acmeDnsRecord) = await FindDnsZone(wildcardUrl);

        var dnsRecordsResult = await cloudflareClient.GetAsync(string.Format(listDnsRecordsTemplate, targetZoneId));
        var dnsRequestContent = await dnsRecordsResult.Content.ReadAsStringAsync();
        var dnsRecords = JsonSerializer.Deserialize<CloudflareDnsRecordsResponse>(dnsRequestContent)!.Result;
        var targetDnsRecord = dnsRecords.First(x =>
                x.Name == wildcardUrl.Replace("*", acmePrefix)
                && x.Content == '"'+dnsText+'"');

        var response = await cloudflareClient.DeleteAsync(string.Format(deleteDnsRecordTemplate, targetZoneId, targetDnsRecord.Id));
        if (!response.IsSuccessStatusCode)
        {
            throw new Exception($"Failed to delete CloudflareDns Record for {targetDnsRecord.Id} with status {response.StatusCode}");
        }
    }

    private async Task<(HttpClient cloudflareClient, string targetZoneId, DnsRecord? acmeDnsRecord)> FindDnsZone(string wildcardUrl)
    {
        var cloudflareClient = _httpClient;
        var zoneResult = await cloudflareClient.GetAsync(getZonesUrl);
        if (!zoneResult.IsSuccessStatusCode)
        {
            throw new Exception($"CloudFlare get zones responded with {zoneResult.StatusCode}");
        }
        var requestContent = await zoneResult.Content.ReadAsStringAsync();
        var zones = JsonSerializer.Deserialize<CloudflareZoneResponse>(requestContent, new JsonSerializerOptions { PropertyNameCaseInsensitive = true })!.Result;

        // destroys all but full domain name. Ex *.*.test.com -> test.com
        var targetZone = string.Join('.', wildcardUrl.Split('.').TakeLast(2));
        var targetZoneId = zones.Find(x => x.Name == targetZone)!.Id;

        var dnsRecordsResult = await cloudflareClient.GetAsync(string.Format(listDnsRecordsTemplate, targetZoneId));

        if (!dnsRecordsResult.IsSuccessStatusCode)
        {
            throw new Exception($"Cloud flare list dns records responded with {dnsRecordsResult.StatusCode}");
        }

        var dnsRequestContent = await dnsRecordsResult.Content.ReadAsStringAsync();
        var dnsRecords = JsonSerializer.Deserialize<CloudflareDnsRecordsResponse>(dnsRequestContent)!.Result;
        var acmeDnsRecord = dnsRecords.FirstOrDefault(x => x.Name == wildcardUrl.Replace("*", acmePrefix));
        return (cloudflareClient, targetZoneId, acmeDnsRecord);
    }

    public class CloudflareZoneResponse
    {
        [JsonPropertyName("result")]
        public List<Zone> Result { get; set; } = new();
    }

    public class Zone
    {
        [JsonPropertyName("id")]
        public string Id { get; set; } = string.Empty;

        [JsonPropertyName("name")]
        public string Name { get; set; } = string.Empty;
    }


    public class CloudflareDnsRecordsResponse
    {
        [JsonPropertyName("result")]
        public List<DnsRecord> Result { get; set; } = new();
    }

    public class DnsRecord
    {
        [JsonPropertyName("id")]
        public string Id { get; set; } = string.Empty;

        [JsonPropertyName("name")]
        public string Name { get; set; } = string.Empty;

        [JsonPropertyName("type")]
        public string Type { get; set; } = string.Empty;

        [JsonPropertyName("content")]
        public string Content { get; set; } = string.Empty;

        [JsonPropertyName("ttl")]
        public int Ttl { get; set; }

        [JsonPropertyName("proxied")]
        public bool Proxied { get; set; }

        [JsonPropertyName("proxiable")]
        public bool Proxiable { get; set; }

        [JsonPropertyName("comment")]
        public string? Comment { get; set; }

        [JsonPropertyName("comment_modified_on")]
        public DateTime? CommentModifiedOn { get; set; }

        [JsonPropertyName("tags")]
        public List<string> Tags { get; set; } = new();

        [JsonPropertyName("tags_modified_on")]
        public DateTime? TagsModifiedOn { get; set; }

        [JsonPropertyName("created_on")]
        public DateTime CreatedOn { get; set; }

        [JsonPropertyName("modified_on")]
        public DateTime ModifiedOn { get; set; }

        [JsonPropertyName("meta")]
        public Dictionary<string, object> Meta { get; set; } = [];
    }


}

