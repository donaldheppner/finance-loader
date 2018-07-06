using Newtonsoft.Json;

namespace FinanceLoader.Functions.Values
{
    public class RuleConflictValue
    {
        [JsonProperty("transaction")]
        public TransactionValue Transaction { get; set; }

        [JsonProperty("ruleIds")]
        public string[] RuleIds { get; set; }
    }

    public class RuleConflictReportValue
    {
        [JsonProperty("conflicts")]
        public RuleConflictValue[] Conflicts { get; set; }

        [JsonProperty("rules")]
        public RuleValue[] Rules { get; set; }
    }
}
