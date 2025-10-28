using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Yarp.ProxyManagerBlazor.Data;

namespace Yarp.SqliteConfig
{
    public interface IYarpDbContext
    {
        public DbSet<RouteEntity> Routes { get; set; }
        public DbSet<ClusterEntity> Clusters { get; set; }

        int SaveChanges();
    }
}
