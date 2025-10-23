
using System.Text.Json;
using Xunit.Abstractions;
using Yarp.ReverseProxy.Configuration;

namespace Test.Yarp.ProxyManager;

public class ConfigTest
{
    private readonly ITestOutputHelper _output;

    public ConfigTest(ITestOutputHelper output)
    {
        _output = output;
    }

    [Fact]
    public void Test1()
    {
        var Routes = new List<RouteConfig>() {
            new RouteConfig()
            {
                ClusterId = "test",
                RouteId = "testRoute",
                Order = -1,
                Match = new RouteMatch()
                {
                    Hosts = new List<string> { "example.firmz.xyz" },
                    Path = "{**catch-all}"
                }
            },
        };
        var Clusters = new List<ClusterConfig> {
            new ClusterConfig
            {
                ClusterId = "test",
                Destinations = new Dictionary<string, DestinationConfig>() // TO do finsih this get json
                {

                        ["testDestination" ] = new DestinationConfig()
                        {
                            Address = "https://example.com/",
                        }
                }
            }
        };

        var serlializedRoutes = JsonSerializer.Serialize(Routes);
        var serlializedClusters = JsonSerializer.Serialize(Clusters);
        _output.WriteLine($"Routes:{serlializedRoutes}");
        _output.WriteLine($"Routes:{serlializedClusters}");

        Assert.IsType<string>(serlializedRoutes);
    }
}
