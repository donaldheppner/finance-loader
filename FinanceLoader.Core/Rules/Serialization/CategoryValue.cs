using Newtonsoft.Json;
using System.Collections.Generic;

namespace FinanceLoader.Core.Rules.Serialization
{
    public class CategoryValue
    {
        [JsonProperty("name", Required = Required.Always)]
        public string Name { get; set; }

        [JsonProperty("rules", NullValueHandling = NullValueHandling.Ignore)]
        public List<TransactionRuleValue> Rules { get; set; }
    }
}