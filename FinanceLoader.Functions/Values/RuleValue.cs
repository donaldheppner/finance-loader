using Newtonsoft.Json;

namespace FinanceLoader.Functions.Values
{
    public class ValueConstraintValue
    {
        [JsonProperty("min")]
        public decimal? Min { get; set; }
        [JsonProperty("max")]
        public decimal? Max { get; set; }
        [JsonProperty("value")]
        public decimal? Value { get; set; }
    }

    public class RuleValue
    {
        [JsonProperty("id")]
        public string RuleId { get; set; }
        [JsonProperty("category")]
        public string Category { get; set; }
        [JsonProperty("description")]
        public string Description { get; set; }
        [JsonProperty("notDescription")]
        public string NotDescription { get; set; }
        [JsonProperty("source")]
        public string Source { get; set; }
        [JsonProperty("credit")]
        public ValueConstraintValue Credit { get; set; }
        [JsonProperty("debit")]
        public ValueConstraintValue Debit { get; set; }
        [JsonProperty("balance")]
        public ValueConstraintValue Balance { get; set; }
        [JsonProperty("tags")]
        public string[] Tags { get; set; }
        [JsonProperty("precedence")]
        public int? Precendence { get; set; }
    }
}
