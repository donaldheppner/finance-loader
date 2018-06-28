using Newtonsoft.Json;

namespace FinanceLoader.Functions.Values
{
    public class TransactionReportValue : TransactionValue
    {
        [JsonProperty("category")]
        public string Category { get; set; }

        [JsonProperty("tags")]
        public string[] Tags { get; set; }

        [JsonProperty("ruleId")]
        public string RuleId { get; set; }
    }
}
