using Certes.Acme;
using Certes;
using Certes.Acme.Resource;
using Yarp.SqliteCertCache;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using Microsoft.Extensions.Configuration;

namespace Test.Yarp.SqliteSSL;

public class Tests
{
    private const string userSecretKey = "cloudflare-api-key";
    private string _acmeAccountPemKey = "";
    IConfiguration _config;
    private const string fullUrl = "*.test.donotuse.firmz.xyz";

    [SetUp]
    public void Setup()
    {
        _config = new ConfigurationBuilder()
            .AddUserSecrets(userSecretKey)   
            .Build();
    }

    [Test, Order(1)]
    public async Task CertesNewAccountDNSTestAsync()
    {
        var acmeChallengeUrl ="_acme-challenge."+fullUrl.Replace("*.", string.Empty);
        var acme = new AcmeContext(WellKnownServers.LetsEncryptStagingV2, http: new AcmeHttpClient(WellKnownServers.LetsEncryptStagingV2), badNonceRetryCount: 5);
        var account = await acme.NewAccount("firmzman123+certs@gmail.com", true);
        
        // Save the account key for later use
        _acmeAccountPemKey = acme.AccountKey.ToPem();
        var order = await acme.NewOrder(new[] { fullUrl });
        var authz = (await order.Authorizations()).First();
        var dnsChallenge = await authz.Dns();
        var dnsTxt = acme.AccountKey.DnsTxt(dnsChallenge.Token);
        var cloudflareDns = new CloudFlareDnsChallengeHandler(new HttpClient(), _config);
        await cloudflareDns.AddTxtDnsRecord(dnsTxt, fullUrl);
        var privateKey = KeyFactory.NewKey(KeyAlgorithm.ES256);
        var crsInfo = new CsrInfo()
        {
            CountryName = "US",
            State = "KY",
            Locality = "Louisville",
            Organization = "Firmz",
            OrganizationUnit = "Dev",
            CommonName = fullUrl,
        };
        CertificateChain cert;
       
        var res = await authz.Resource();

        while(res?.Status != AuthorizationStatus.Pending)
        {
            res = await authz.Resource();
            await Task.Delay(500);
        }

        await Task.Delay(8000);
        await dnsChallenge.Validate();
        
        while(res?.Status != AuthorizationStatus.Valid && res?.Status != AuthorizationStatus.Invalid)
        {
            res = await authz.Resource();
        }
        
        if(res?.Status == AuthorizationStatus.Invalid)
        {
            await cloudflareDns.RemoveTxtDnsRecord(dnsTxt, fullUrl);
            throw new Exception($"Failed callenge {res.Status}. {res.Challenges.First(x => x.Status == ChallengeStatus.Invalid).Error.Detail}");
        }

        order = acme.Order(order.Location);

        cert = await order.Generate(crsInfo, privateKey, null,retryCount: 20);

        await cloudflareDns.RemoveTxtDnsRecord(dnsTxt, fullUrl);
        var pfxBuilder = cert.ToPfx(privateKey);
        pfxBuilder.AddIssuer(Encoding.UTF8.GetBytes(stagingCert));
        var pfx = pfxBuilder.Build("my-cert", "abcd1234");
        // SYSLIB0057: use X509CertificateLoader instead of constructor/import
        X509Certificate2 certificate = X509CertificateLoader.LoadPkcs12(pfx, "abcd1234");
        
        Assert.That(certificate.SubjectName.Name, Is.EqualTo("CN="+fullUrl));
        Assert.Pass();
    }

    public static async Task RetryAsync(
                            Func<Task> action,
                            int maxAttempts,
                            TimeSpan delay)
    {
        for (int attempt = 1; attempt <= maxAttempts; attempt++)
        {
            try
            {
                await action();
                return; // success
            }
            catch when (attempt < maxAttempts)
            {
                await Task.Delay(delay);
            }
        }
    }
    public static async Task<T> RetryAsync<T>(
                                Func<Task<T>> action,
                                int maxAttempts,
                                TimeSpan delay)
    {
        for (int attempt = 1; attempt <= maxAttempts; attempt++)
        {
            try
            {
                return await action();
            }
            catch when (attempt < maxAttempts)
            {
                await Task.Delay(delay);
            }
        }

        throw new InvalidOperationException("Unreachable");
    }

    private static string stagingCert = @"-----BEGIN CERTIFICATE-----
MIIFmDCCA4CgAwIBAgIQU9C87nMpOIFKYpfvOHFHFDANBgkqhkiG9w0BAQsFADBm
MQswCQYDVQQGEwJVUzEzMDEGA1UEChMqKFNUQUdJTkcpIEludGVybmV0IFNlY3Vy
aXR5IFJlc2VhcmNoIEdyb3VwMSIwIAYDVQQDExkoU1RBR0lORykgUHJldGVuZCBQ
ZWFyIFgxMB4XDTE1MDYwNDExMDQzOFoXDTM1MDYwNDExMDQzOFowZjELMAkGA1UE
BhMCVVMxMzAxBgNVBAoTKihTVEFHSU5HKSBJbnRlcm5ldCBTZWN1cml0eSBSZXNl
YXJjaCBHcm91cDEiMCAGA1UEAxMZKFNUQUdJTkcpIFByZXRlbmQgUGVhciBYMTCC
AiIwDQYJKoZIhvcNAQEBBQADggIPADCCAgoCggIBALbagEdDTa1QgGBWSYkyMhsc
ZXENOBaVRTMX1hceJENgsL0Ma49D3MilI4KS38mtkmdF6cPWnL++fgehT0FbRHZg
jOEr8UAN4jH6omjrbTD++VZneTsMVaGamQmDdFl5g1gYaigkkmx8OiCO68a4QXg4
wSyn6iDipKP8utsE+x1E28SA75HOYqpdrk4HGxuULvlr03wZGTIf/oRt2/c+dYmD
oaJhge+GOrLAEQByO7+8+vzOwpNAPEx6LW+crEEZ7eBXih6VP19sTGy3yfqK5tPt
TdXXCOQMKAp+gCj/VByhmIr+0iNDC540gtvV303WpcbwnkkLYC0Ft2cYUyHtkstO
fRcRO+K2cZozoSwVPyB8/J9RpcRK3jgnX9lujfwA/pAbP0J2UPQFxmWFRQnFjaq6
rkqbNEBgLy+kFL1NEsRbvFbKrRi5bYy2lNms2NJPZvdNQbT/2dBZKmJqxHkxCuOQ
FjhJQNeO+Njm1Z1iATS/3rts2yZlqXKsxQUzN6vNbD8KnXRMEeOXUYvbV4lqfCf8
mS14WEbSiMy87GB5S9ucSV1XUrlTG5UGcMSZOBcEUpisRPEmQWUOTWIoDQ5FOia/
GI+Ki523r2ruEmbmG37EBSBXdxIdndqrjy+QVAmCebyDx9eVEGOIpn26bW5LKeru
mJxa/CFBaKi4bRvmdJRLAgMBAAGjQjBAMA4GA1UdDwEB/wQEAwIBBjAPBgNVHRMB
Af8EBTADAQH/MB0GA1UdDgQWBBS182Xy/rAKkh/7PH3zRKCsYyXDFDANBgkqhkiG
9w0BAQsFAAOCAgEAncDZNytDbrrVe68UT6py1lfF2h6Tm2p8ro42i87WWyP2LK8Y
nLHC0hvNfWeWmjZQYBQfGC5c7aQRezak+tHLdmrNKHkn5kn+9E9LCjCaEsyIIn2j
qdHlAkepu/C3KnNtVx5tW07e5bvIjJScwkCDbP3akWQixPpRFAsnP+ULx7k0aO1x
qAeaAhQ2rgo1F58hcflgqKTXnpPM02intVfiVVkX5GXpJjK5EoQtLceyGOrkxlM/
sTPq4UrnypmsqSagWV3HcUlYtDinc+nukFk6eR4XkzXBbwKajl0YjztfrCIHOn5Q
CJL6TERVDbM/aAPly8kJ1sWGLuvvWYzMYgLzDul//rUF10gEMWaXVZV51KpS9DY/
5CunuvCXmEQJHo7kGcViT7sETn6Jz9KOhvYcXkJ7po6d93A/jy4GKPIPnsKKNEmR
xUuXY4xRdh45tMJnLTUDdC9FIU0flTeO9/vNpVA8OPU1i14vCz+MU8KX1bV3GXm/
fxlB7VBBjX9v5oUep0o/j68R/iDlCOM4VVfRa8gX6T2FU7fNdatvGro7uQzIvWof
gN9WUwCbEMBy/YhBSrXycKA8crgGg3x1mIsopn88JKwmMBa68oS7EHM9w7C4y71M
7DiA+/9Qdp9RBWJpTS9i/mDnJg1xvo8Xz49mrrgfmcAXTCJqXi24NatI3Oc=
-----END CERTIFICATE-----";
}
