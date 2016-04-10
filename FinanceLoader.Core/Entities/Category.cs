using System;
using System.ComponentModel.DataAnnotations.Schema;
using Newtonsoft.Json;

namespace FinanceLoader.Core.Entities
{
    [Table("Category")]
    public class Category
    {
        [JsonIgnore]
        public int CategoryId { get; set; }

        [JsonProperty("name")]
        public string Name { get; set; }
    }
}
