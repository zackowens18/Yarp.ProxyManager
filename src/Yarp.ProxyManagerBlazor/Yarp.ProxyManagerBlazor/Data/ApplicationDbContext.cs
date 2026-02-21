using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Yarp.SqliteConfig;
using Yarp.SqliteCertCache;

namespace Yarp.ProxyManagerBlazor.Data
{
    public class ApplicationDbContext : IdentityDbContext<ApplicationUser>, IYarpDbContext
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options)
        {
        }

        public DbSet<RouteEntity> Routes { get; set; }
        public DbSet<ClusterEntity> Clusters { get; set; }
        public DbSet<CertificateEntity> Certificates { get; set; }

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);
            // Add any custom model configurations here
            builder.AddSqliteYarpModels();
            // certificate table supported by cert cache helper
            builder.AddCertificate();
        }
    }
}
