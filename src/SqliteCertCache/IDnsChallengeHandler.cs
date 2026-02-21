namespace Yarp.SqliteCertCache;

public interface IDnsChallengeHandler
{
    Task AddTxtDnsRecord(string dnsText, string wildcardUrl);

    Task RemoveTxtDnsRecord(string dnsText, string wildcardUrl);
}

