using Newtonsoft.Json;
using System.ComponentModel;

namespace FinanceLoader.Core.Rules.Serialization
{
    public class TransactionRuleValue
    {
        [JsonProperty("description", NullValueHandling = NullValueHandling.Ignore)]
        public string Description { get; set; }

        [JsonProperty("descriptionNotMatch", NullValueHandling = NullValueHandling.Ignore)]
        public string DescriptionNotMatch { get; set; }

        [JsonProperty("source", NullValueHandling = NullValueHandling.Ignore)]
        public string Source { get; set; }

        [JsonProperty("debit", NullValueHandling = NullValueHandling.Ignore)]
        public ValueRuleValue Debit { get; set; }

        [JsonProperty("credit", NullValueHandling = NullValueHandling.Ignore)]
        public ValueRuleValue Credit { get; set; }

        [JsonProperty("balance", NullValueHandling = NullValueHandling.Ignore)]
        public ValueRuleValue Balance { get; set; }

        [JsonProperty("precedence", DefaultValueHandling = DefaultValueHandling.Ignore)]
        [DefaultValue(1)]
        public int Precedence { get; set; }

        [JsonProperty("tags", NullValueHandling = NullValueHandling.Ignore)]
        public string Tags { get; set; }
    }
}
