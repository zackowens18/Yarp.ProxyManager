using Microsoft.EntityFrameworkCore;
using Yarp.ProxyManagerBlazor.Data;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;


namespace Yarp.SqliteConfig
{
    public static class SqliteYarpModelHelper
    {
        public static void AddSqliteYarpModels(this ModelBuilder builder)
        {
            builder.Entity<RouteEntity>().ToTable("YarpRoute");
            builder.Entity<ClusterEntity>().ToTable("YarpCluster");
        }
    }
}
