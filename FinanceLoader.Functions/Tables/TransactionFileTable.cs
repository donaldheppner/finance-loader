using Microsoft.WindowsAzure.Storage.Table;

namespace FinanceLoader.Functions.Tables
{
    /// <summary>
    /// used to record any uploaded transaction file
    /// </summary>
    class TransactionFileTable : TableEntity
    {
        public const string TableName = "TransactionFile";

        public TransactionFileTable()
        {
        }

        public TransactionFileTable(string userId, string blobName, string originalFileName) : base(userId, blobName)
        {
            OriginalFileName = originalFileName;
        }

        public string UserId => PartitionKey;
        public string FileName => RowKey;

        public string OriginalFileName { get; set; }
    }
}
