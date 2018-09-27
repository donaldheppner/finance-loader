using Newtonsoft.Json;

namespace FinanceLoader.Common.Values
{
    /// <summary>
    /// A transaction
    /// </summary>
    public class TransactionValue
    {
        [JsonProperty("id")]
        public string TransactionId { get; set; }

        [JsonProperty("transactionDate")]
        public int TransactionDate { get; set; }

        [JsonProperty("description")]
        public string Description { get; set; }

        [JsonProperty("debit", NullValueHandling = NullValueHandling.Ignore)]
        public decimal? Debit { get; set; }

        [JsonProperty("credit", NullValueHandling = NullValueHandling.Ignore)]
        public decimal? Credit { get; set; }

        [JsonProperty("balance", NullValueHandling = NullValueHandling.Ignore)]
        public decimal? Balance { get; set; }

        [JsonProperty("source", NullValueHandling = NullValueHandling.Ignore)]
        public string Source { get; set; }

        [JsonProperty("categoryOverride", NullValueHandling = NullValueHandling.Ignore)]
        public string CategoryOverride { get; set; }

        [JsonProperty("tagsOverride", NullValueHandling = NullValueHandling.Ignore)]
        public string[] TagsOverride { get; set; }

        [JsonProperty("raw", NullValueHandling = NullValueHandling.Ignore)]
        public string Raw { get; set; }
    }
}
