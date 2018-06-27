using Newtonsoft.Json;

namespace FinanceLoader.Functions.Values
{
    class TransactionFileMessageValue
    {
        public TransactionFileMessageValue()
        {
        }

        public TransactionFileMessageValue(string userId, string blobName)
        {
            UserId = userId;
            BlobName = blobName;
        }

        [JsonProperty("userId")]
        public string UserId { get; set; }

        [JsonProperty("blobName")]
        public string BlobName { get; set; }
    }
}
