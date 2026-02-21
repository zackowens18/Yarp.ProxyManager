
using System.Collections.Concurrent;
using System.Security.Cryptography.X509Certificates;
using Microsoft.Extensions.DependencyInjection;
using Yarp.SqliteConfig;

namespace Yarp.SqliteCertCache;

/// <summary>
/// Provides SSL certificates from SQLite database storage with in-memory caching
/// </summary>
public class SqliteCertificateSource : ICertificateSource
{
    private readonly ConcurrentDictionary<string, X509Certificate2> _certificateCache = [];
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly SqliteSslManagerService _sslManager;

    public SqliteCertificateSource(IServiceScopeFactory scopeFactory, SqliteSslManagerService sslManager)
    {
        _scopeFactory = scopeFactory;
        _sslManager = sslManager;
    }

    public void SetSslCertificate(string dnsRecord, X509Certificate2 cert)
    {
        if(cert?.Subject != dnsRecord || cert?.NotAfter < DateTime.UtcNow)
        {
            throw new Exception($"Invalid X509Cert received for {dnsRecord}");
        }

        // Always update the in-memory cache
        _certificateCache.AddOrUpdate(
            key: dnsRecord,
            addValueFactory: k => cert,
            updateValueFactory: (k, oldCert) =>
            {
                oldCert?.Dispose();
                return cert;
            });
    }
    
    public X509Certificate2? GetSsLCertificate(string dnsRecord)
    {
        // Try in-memory cache first
        if(_certificateCache.TryGetValue(dnsRecord, out X509Certificate2? cert))
        {
            return cert;
        }

        // Try to retrieve from database via the SSL manager
        try
        {
            using var scope = _scopeFactory.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<IYarpDbContext>();

            var certEntity = db.Certificates.FirstOrDefault(c => c.DnsRecord == dnsRecord);
            if (certEntity != null && !string.IsNullOrEmpty(certEntity.Certificate))
            {
                try
                {
                    var pfxBytes = Convert.FromBase64String(certEntity.Certificate);
                    // Try to load with a default password or stored password
                    var x509Cert = new X509Certificate2(pfxBytes);
                    
                    // Cache it in memory for future access
                    _certificateCache.TryAdd(dnsRecord, x509Cert);
                    
                    return x509Cert;
                }
                catch (Exception ex)
                {
                    // Log error but don't throw - certificate may be corrupted
                    System.Diagnostics.Debug.WriteLine($"Failed to load certificate for {dnsRecord}: {ex.Message}");
                    return null;
                }
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error accessing certificate database for {dnsRecord}: {ex.Message}");
        }

        return null;
    }

    /// <summary>
    /// Clears the in-memory certificate cache
    /// </summary>
    public void ClearCache()
    {
        foreach (var cert in _certificateCache.Values)
        {
            cert?.Dispose();
        }
        _certificateCache.Clear();
    }

    /// <summary>
    /// Disposes all cached certificates
    /// </summary>
    public void Dispose()
    {
        ClearCache();
    }
}

