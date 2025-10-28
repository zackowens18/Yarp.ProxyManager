using System.ComponentModel.DataAnnotations;

namespace Yarp.ProxyManagerBlazor.Data
{
    public class ClusterEntity
    {
        [Key]
        public required string ClusterId { get; set; }
        public required string JsonConfig { get; set; }
    }
}
