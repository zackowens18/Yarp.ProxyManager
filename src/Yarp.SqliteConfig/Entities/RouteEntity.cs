using System.ComponentModel.DataAnnotations;

namespace Yarp.ProxyManagerBlazor.Data
{
    public class RouteEntity
    {
        [Key]
        public required string RouteId { get; set; }
        public required string JsonConfig { get; set; }
    }
}
