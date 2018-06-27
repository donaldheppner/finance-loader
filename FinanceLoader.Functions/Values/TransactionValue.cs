using System;
using Newtonsoft.Json;

namespace FinanceLoader.Functions.Values
{
    /// <summary>
    /// A loaded transaction
    /// </summary>
    public class TransactionValue
    {
        [JsonProperty("transactionDate")]
        public DateTime TransactionDate { get; set; }

        [JsonProperty("description")]
        public string Description { get; set; }

        [JsonProperty("debit")]
        public decimal Debit { get; set; }

        [JsonProperty("credit")]
        public decimal Credit { get; set; }

        [JsonProperty("balance")]
        public decimal Balance { get; set; }

        [JsonProperty("source")]
        public string Source { get; set; }

        [JsonProperty("category")]
        public string Category { get; set; }

        [JsonProperty("categoryOverride")]
        public string CategoryOverride { get; set; }

        [JsonProperty("tags")]
        public string[] Tags { get; set; }

        [JsonProperty("isDeleted")]
        public bool IsDeleted { get; set; }

    }
}
