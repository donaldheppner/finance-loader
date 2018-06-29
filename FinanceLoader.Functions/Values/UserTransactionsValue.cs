using Newtonsoft.Json;

namespace FinanceLoader.Functions.Values
{
    /// <summary>
    /// Represents a set of transactions for a user; used to queue transactions for processing (queue message format)
    /// </summary>
    public class UserTransactionsValue
    {
        public UserTransactionsValue() { }

        public UserTransactionsValue(string userId, TransactionValue[] transactions)
        {
            UserId = userId;
            Transactions = transactions;
        }

        [JsonProperty("userId")]
        public string UserId { get; set; }

        [JsonProperty("transactions")]
        public TransactionValue[] Transactions { get; set; }
    }
}
