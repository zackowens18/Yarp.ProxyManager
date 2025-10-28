using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Yarp.SqliteConfig;

namespace Yarp.ProxyManagerBlazor.Data
{
    public class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : 
        IdentityDbContext<ApplicationUser>(options), IYarpDbContext
    {
        public DbSet<RouteEntity> Routes { get; set; }
        public DbSet<ClusterEntity> Clusters { get; set; }

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);
            // Add any custom model configurations here
            builder.AddSqliteYarpModels();

            //builder.Entity<RouteEntity>()
            //.Property(x => x.JsonConfig)
            //.IsRequired();
        }
    }
}
