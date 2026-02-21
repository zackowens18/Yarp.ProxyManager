using System.Security.Cryptography.X509Certificates;

namespace Yarp.SqliteCertCache;

public interface ICertificateSource
{
    public X509Certificate2? GetSsLCertificate(string url);
    public void SetSslCertificate(string url, X509Certificate2 certificate);
}

