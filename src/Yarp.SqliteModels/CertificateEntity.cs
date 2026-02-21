using System.ComponentModel.DataAnnotations;

namespace Yarp.SqliteCertCache
{
    public class CertificateEntity
    {
        [Key]
        public required string DnsRecord {  get; set; }

        public required string Certificate { get; set; }

        public DateTime ExpiresAt { get; set; }
        
        public DateTime RefreshDate { get; set; }

        public DateTime ExpirationDate { get; set; }
    }
}