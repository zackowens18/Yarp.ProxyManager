using Microsoft.Extensions.DependencyInjection;
using Yarp.ReverseProxy.Configuration;

public static class SqliteConfigProviderExtensions
{
    public static IReverseProxyBuilder LoadFromSqlite(this IReverseProxyBuilder builder)
    {
        builder.Services.AddSingleton<SqliteConfigProvider>();
        builder.Services.AddSingleton<IProxyConfigProvider>(s => s.GetRequiredService<SqliteConfigProvider>());
        return builder;
    }
}

