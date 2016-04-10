using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;
using Newtonsoft.Json;

namespace FinanceLoader.Core.Entities
{
    [Table("Tag")]
    public class Tag
    {
        [JsonIgnore]
        public int TagId { get; set; }

        [JsonProperty("name")]
        public string Name { get; set; }

        [JsonIgnore]
        public virtual ICollection<Transaction> Transactions { get; set; }

        public override string ToString()
        {
            return Name;
        }
    }
}
