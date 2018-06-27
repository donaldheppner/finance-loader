using Newtonsoft.Json;

namespace FinanceLoader.Functions.Values
{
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
