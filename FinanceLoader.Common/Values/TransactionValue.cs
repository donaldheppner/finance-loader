using Newtonsoft.Json;
using System.Security.Cryptography;
using System.Text;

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

        public void UpdateTransactionId()
        {
            TransactionId = GenerateTransactionId(TransactionDate, Description, Debit, Credit);
        }

        public static string GenerateTransactionId(int transactionDate, string description, decimal? debit, decimal? credit)
        {
            var document = $"{transactionDate}{description.ToUpperInvariant()}D{debit ?? 0:F2}C{credit ?? 0:F2}";
            using (var hash = SHA256.Create())
            {
                var bytes = Encoding.UTF8.GetBytes(document);
                var base64String = System.Convert.ToBase64String(hash.ComputeHash(bytes));
                // make it friendly
                base64String = base64String.Replace('/', '_');
                base64String = base64String.Replace('+', '-');
                return $"{transactionDate:D8}{base64String}";
            }
        }
    }
}
