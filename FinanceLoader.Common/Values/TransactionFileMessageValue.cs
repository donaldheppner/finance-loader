using Newtonsoft.Json;

namespace FinanceLoader.Common.Values
{
    public class TransactionFileMessageValue
    {
        public TransactionFileMessageValue()
        {
        }

        public TransactionFileMessageValue(string userId, string blobName, string originalFileName)
        {
            UserId = userId;
            BlobName = blobName;
            OriginalFileName = originalFileName;
        }

        [JsonProperty("userId")]
        public string UserId { get; set; }

        [JsonProperty("blobName")]
        public string BlobName { get; set; }

        [JsonProperty("originalFileName")]
        public string OriginalFileName { get; set; }
    }
}
