using Newtonsoft.Json;

namespace FinanceLoader.Functions.Values
{
    public class TransactionReportValue : TransactionValue
    {
        [JsonProperty("category")]
        public string Category { get; set; }

        [JsonProperty("tags")]
        public string[] Tags { get; set; }

        [JsonProperty("matchedRuleId")]
        public string MatchedRuleId { get; set; }
    }
}
