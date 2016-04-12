using Newtonsoft.Json;
using System.Collections.Generic;

namespace FinanceLoader.Core.Rules.Serialization
{
    public class RulesValue
    {
        [JsonProperty("categories", Required = Required.Always)]
        public List<CategoryValue> Categories { get; set; }
    }
}
