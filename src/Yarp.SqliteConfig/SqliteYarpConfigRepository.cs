using System.Text.Json;
using Yarp.ProxyManagerBlazor.Data;
using Yarp.SqliteConfig;
using Yarp.ReverseProxy.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Primitives;
using Microsoft.EntityFrameworkCore;

public sealed class SqliteConfigProvider : IProxyConfigProvider
{
    private readonly IServiceScopeFactory _scopeFactory;
    private SqliteProxyConfig _config;

    public SqliteConfigProvider(IServiceScopeFactory scopeFactory)
    {
        _scopeFactory = scopeFactory;
        _config = (SqliteProxyConfig)GetConfig() ?? new SqliteProxyConfig(new List<RouteConfig>(), new List<ClusterConfig>());
    }

    public IReadOnlyList<RouteConfig> GetRoutes()
    {
        using var scope = _scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<IYarpDbContext>();
        var routeConfig = db.Routes
            .Select(r => r.JsonConfig)
            .ToList();

        var routes = new List<RouteConfig>();
        foreach (var item in routeConfig)
        {
            routes.Add(JsonSerializer.Deserialize<RouteConfig>(item)!);
        }
        return routes;

    }

    public IReadOnlyList<ClusterConfig> GetClusters()
    {
        using var scope = _scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<IYarpDbContext>();
        var clusterConfig = db.Clusters
            .Select(r => r.JsonConfig)
            .ToList();

        var clusters = new List<ClusterConfig>();
        foreach (var item in clusterConfig)
        {
            clusters.Add(JsonSerializer.Deserialize<ClusterConfig>(item)!);
        }

        return clusters;

    }
    public void Update(IReadOnlyList<RouteConfig> routes, IReadOnlyList<ClusterConfig> clusters)
    {
        var newConfig = new SqliteProxyConfig(routes, clusters);
        UpdateInternal(newConfig);
    }

    public void Update(IReadOnlyList<RouteConfig> routes, IReadOnlyList<ClusterConfig> clusters, string revisionId)
    {
        var newConfig = new SqliteProxyConfig(routes, clusters, revisionId);
        UpdateInternal(newConfig);
    }
    private void UpdateInternal(SqliteProxyConfig newConfig)
    {
        var db = _scopeFactory.CreateAsyncScope().ServiceProvider.GetRequiredService<IYarpDbContext>();

        db.Routes.ExecuteDelete();

        var serializedRoutes = newConfig.Routes.Select(x => new RouteEntity()
        {
            RouteId = x.RouteId,
            JsonConfig = JsonSerializer.Serialize(x)
        }).ToList();

        serializedRoutes.ForEach(x => db.Routes.Add(x));

        db.Clusters.ExecuteDelete();
        // Serialize the new routes
        var serializedCluster = newConfig.Clusters.Select(x => new ClusterEntity()
        {
            ClusterId = x.ClusterId,
            JsonConfig = JsonSerializer.Serialize(x)
        }).ToList();

        serializedCluster.ForEach(x => db.Clusters.Add(x));

        db.SaveChanges();

        var oldConfig = Interlocked.Exchange(ref _config, newConfig);

        oldConfig.SignalChange();
    }

    public IProxyConfig GetConfig()
    {
        return _config;
    }


    private class SqliteProxyConfig : IProxyConfig
    {
        private readonly CancellationTokenSource _cts = new CancellationTokenSource();
        public SqliteProxyConfig(IReadOnlyList<RouteConfig> routes, IReadOnlyList<ClusterConfig> clusters)
            : this(routes, clusters, Guid.NewGuid().ToString()) { }


        public SqliteProxyConfig(IReadOnlyList<RouteConfig> routes, IReadOnlyList<ClusterConfig> clusters, string revisionId)
        {
            ArgumentNullException.ThrowIfNull(revisionId);
            RevisionId = revisionId;
            Routes = routes;
            Clusters = clusters;
            ChangeToken = new CancellationChangeToken(_cts.Token);
        }

        public string RevisionId { get; }

        public IReadOnlyList<RouteConfig> Routes { get; }

        public IReadOnlyList<ClusterConfig> Clusters { get; }

        public IChangeToken ChangeToken { get; }

        internal void SignalChange()
        {
            _cts.Cancel();
        }
    }
}

