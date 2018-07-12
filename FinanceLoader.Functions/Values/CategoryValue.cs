using Newtonsoft.Json;

namespace FinanceLoader.Functions.Values
{
    public class CategoryValue
    {
        [JsonProperty("name")]
        public string Name { get; set; }

        [JsonProperty("rules")]
        public RuleValue[] Rules { get; set; }
    }
}
