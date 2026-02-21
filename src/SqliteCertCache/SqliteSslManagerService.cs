using Certes;
using Certes.Acme;
using Certes.Acme.Resource;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using Yarp.SqliteConfig;

namespace Yarp.SqliteCertCache
{
    /// <summary>
    /// Background service that manages SSL certificate lifecycle including:
    /// - Generating new certificates from Let's Encrypt using ACME
    /// - Storing certificates in SQLite
    /// - Automatically renewing certificates before expiration
    /// </summary>
    public sealed class SqliteSslManagerService : BackgroundService
    {
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly IDnsChallengeHandler _dnsHandler;
        private readonly ILogger<SqliteSslManagerService> _logger;
        private readonly TimeSpan _checkInterval = TimeSpan.FromHours(6); // Check every 6 hours
        private readonly int _renewalDaysThreshold = 30; // Renew if less than 30 days until expiration

        public SqliteSslManagerService(
            IServiceScopeFactory scopeFactory,
            IDnsChallengeHandler dnsHandler,
            ILogger<SqliteSslManagerService> logger)
        {
            _scopeFactory = scopeFactory;
            _dnsHandler = dnsHandler;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            _logger.LogInformation("SqliteSslManagerService is starting.");

            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    await CheckAndRenewCertificatesAsync(stoppingToken);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error in certificate renewal check");
                }

                await Task.Delay(_checkInterval, stoppingToken);
            }

            _logger.LogInformation("SqliteSslManagerService is stopping.");
        }

        /// <summary>
        /// Checks all stored certificates and renews those approaching expiration
        /// </summary>
        private async Task CheckAndRenewCertificatesAsync(CancellationToken cancellationToken)
        {
            using var scope = _scopeFactory.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<IYarpDbContext>();

            var certificatesNearExpiry = db.Certificates
                .Where(c => c.ExpiresAt <= DateTime.UtcNow.AddDays(_renewalDaysThreshold))
                .ToList();

            foreach (var cert in certificatesNearExpiry)
            {
                try
                {
                    _logger.LogInformation($"Renewing certificate for {cert.DnsRecord}");
                    await RenewCertificateAsync(cert, cancellationToken);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, $"Failed to renew certificate for {cert.DnsRecord}");
                }
            }

            if (certificatesNearExpiry.Count > 0)
            {
                db.SaveChanges();
            }
        }

        /// <summary>
        /// Generates a new certificate for the specified domain using Let's Encrypt ACME
        /// </summary>
        public async Task GenerateAndStoreCertificateAsync(string dnsRecord, string accountEmail = "admin@example.com")
        {
            try
            {
                _logger.LogInformation($"Generating certificate for {dnsRecord}");

                // Initialize ACME context
                var acme = new AcmeContext(WellKnownServers.LetsEncryptV2,
                    http: new AcmeHttpClient(WellKnownServers.LetsEncryptV2),
                    badNonceRetryCount: 5);

                // Create or load account
                var account = await acme.NewAccount(accountEmail, true);
                var accountKeyPem = acme.AccountKey.ToPem();

                // Create order for the domain
                var order = await acme.NewOrder(new[] { dnsRecord });
                var authz = (await order.Authorizations()).First();
                var dnsChallenge = await authz.Dns();
                var dnsTxt = acme.AccountKey.DnsTxt(dnsChallenge.Token);

                // Add DNS challenge
                await _dnsHandler.AddTxtDnsRecord(dnsTxt, dnsRecord);

                // Create CSR
                var privateKey = KeyFactory.NewKey(KeyAlgorithm.ES256);
                var crsInfo = new CsrInfo()
                {
                    CountryName = "US",
                    State = "Kentucky",
                    Locality = "Louisville",
                    Organization = "Organization",
                    OrganizationUnit = "Dev",
                    CommonName = dnsRecord,
                };

                // Wait for DNS propagation
                await Task.Delay(8000);
                await dnsChallenge.Validate();

                // Poll for challenge validation
                var maxAttempts = 60;
                var attempt = 0;
                var res = await authz.Resource();

                while (res?.Status != AuthorizationStatus.Valid &&
                       res?.Status != AuthorizationStatus.Invalid &&
                       attempt < maxAttempts)
                {
                    await Task.Delay(1000);
                    res = await authz.Resource();
                    attempt++;
                }

                if (res?.Status == AuthorizationStatus.Invalid)
                {
                    await _dnsHandler.RemoveTxtDnsRecord(dnsTxt, dnsRecord);
                    var errorDetail = res.Challenges
                        .FirstOrDefault(x => x.Status == ChallengeStatus.Invalid)?.Error?.Detail ?? "Unknown error";
                    throw new Exception($"Challenge failed with status {res.Status}. {errorDetail}");
                }

                // Finalize order
                order = acme.Order(order.Location);
                var cert = await order.Generate(crsInfo, privateKey, null, retryCount: 20);

                // Clean up DNS
                await _dnsHandler.RemoveTxtDnsRecord(dnsTxt, dnsRecord);

                // Build PFX with password
                var pfxPassword = "cert_" + Guid.NewGuid().ToString("N").Substring(0, 16);
                var pfxBuilder = cert.ToPfx(privateKey);
                var pfx = pfxBuilder.Build(dnsRecord, pfxPassword);

                var x509Cert = new X509Certificate2(pfx, pfxPassword);

                // Save to database
                using var scope = _scopeFactory.CreateScope();
                var db = scope.ServiceProvider.GetRequiredService<IYarpDbContext>();

                var existingCert = db.Certificates.FirstOrDefault(c => c.DnsRecord == dnsRecord);
                if (existingCert != null)
                {
                    existingCert.Certificate = Convert.ToBase64String(pfx);
                    existingCert.ExpiresAt = x509Cert.NotAfter;
                    existingCert.RefreshDate = DateTime.UtcNow;
                }
                else
                {
                    var certEntity = new CertificateEntity
                    {
                        DnsRecord = dnsRecord,
                        Certificate = Convert.ToBase64String(pfx),
                        ExpiresAt = x509Cert.NotAfter,
                        RefreshDate = DateTime.UtcNow,
                    };
                    db.Certificates.Add(certEntity);
                }

                db.SaveChanges();
                _logger.LogInformation($"Certificate for {dnsRecord} saved to database. Expires: {x509Cert.NotAfter}");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Failed to generate certificate for {dnsRecord}");
                throw;
            }
        }

        /// <summary>
        /// Renews an existing certificate that's nearing expiration
        /// </summary>
        private async Task RenewCertificateAsync(CertificateEntity certEntity, CancellationToken cancellationToken)
        {
            await GenerateAndStoreCertificateAsync(certEntity.DnsRecord);
        }

        /// <summary>
        /// Retrieves a certificate from the database for a specific DNS record
        /// </summary>
        public X509Certificate2? GetCertificate(string dnsRecord, string pfxPassword)
        {
            using var scope = _scopeFactory.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<IYarpDbContext>();

            var certEntity = db.Certificates.FirstOrDefault(c => c.DnsRecord == dnsRecord);
            if (certEntity == null)
            {
                return null;
            }

            try
            {
                var pfxBytes = Convert.FromBase64String(certEntity.Certificate);
                return new X509Certificate2(pfxBytes, pfxPassword);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Failed to load certificate for {dnsRecord}");
                return null;
            }
        }
    }
}

