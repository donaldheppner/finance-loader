using Newtonsoft.Json;

namespace FinanceLoader.Core.Rules
{
    public class ValueRule
    {
        [JsonProperty(PropertyName = "min")]
        public decimal? Min { get; set; }

        [JsonProperty(PropertyName = "max")]
        public decimal? Max { get; set; }

        [JsonProperty(PropertyName = "value")]
        public decimal? Value { get; set; }
    }
}
