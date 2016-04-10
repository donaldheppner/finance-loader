using System.ComponentModel.DataAnnotations.Schema;
using Newtonsoft.Json;

namespace FinanceLoader.Core.Entities
{
    [Table("Source")]
    public class Source
    {
        [JsonIgnore]
        public int SourceId { get; set; }

        [JsonProperty("name")]
        public string Name { get; set; }

        public override string ToString()
        {
            return Name;
        }
    }
}
