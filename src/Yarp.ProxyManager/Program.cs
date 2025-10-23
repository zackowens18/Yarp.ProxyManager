using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using System.Collections.Immutable;
using System.Collections.ObjectModel;
using Yarp.ReverseProxy.Configuration;

var yarpRouteConfig = ImmutableList.Create<RouteConfig>();
var yarpClusterConfig = ImmutableList.Create<ClusterConfig>();
var temp = new SetConfigPostData(Routes: new List<RouteConfig>() {
    new RouteConfig()
    {
        ClusterId = "test",
        RouteId = "testRoute",
        Match = new RouteMatch()
        {
            Hosts = new List<string> { "example.firmz.xyz" },
            Path = "{**catch-all}"
        }
    },
},
Clusters: new List<ClusterConfig> { new ClusterConfig
{
    ClusterId = "test",
    Destinations = new Dictionary<string, DestinationConfig>() // TO do finsih this get json
    {
        
            ["testDestination" ] = new DestinationConfig()
            {
                Address = "https://example.com/",
            }
    }
}});

var builder = WebApplication.CreateBuilder(args);

var inMemoryConfig = new InMemoryConfigProvider(temp.Routes, temp.Clusters);

builder.Services
    .AddReverseProxy()
    .LoadFromMemory(yarpRouteConfig, yarpClusterConfig);

// Add services to the container.
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();
builder.Logging.ClearProviders();
builder.Logging.AddConsole();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();
//app.MapStaticAssets();
app.MapGet("/getConfig", (InMemoryConfigProvider provider, HttpContext httpContext) =>
{
    var config = provider.GetConfig();
    return config;
})
.WithName("getConfig");


app.MapPost("/setConfig", (InMemoryConfigProvider provider, HttpContext httpContext, SetConfigPostData configPostData) =>
{
    provider.Update(configPostData.Routes, configPostData.Clusters, Guid.NewGuid().ToString());
    var config = httpContext.RequestServices.GetRequiredService<InMemoryConfigProvider>().GetConfig();
    return config;
})
.WithName("setConfig");


app.MapReverseProxy(); 
app.Run();


public record SetConfigPostData(List<RouteConfig> Routes, List<ClusterConfig> Clusters);