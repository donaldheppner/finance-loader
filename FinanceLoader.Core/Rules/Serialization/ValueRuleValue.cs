using Newtonsoft.Json;

namespace FinanceLoader.Core.Rules.Serialization
{
    public class ValueRuleValue
    {
        [JsonProperty(PropertyName = "min", NullValueHandling = NullValueHandling.Ignore)]
        public decimal? Min { get; set; }

        [JsonProperty(PropertyName = "max", NullValueHandling = NullValueHandling.Ignore)]
        public decimal? Max { get; set; }

        [JsonProperty(PropertyName = "value", NullValueHandling = NullValueHandling.Ignore)]
        public decimal? Value { get; set; }
    }
}
