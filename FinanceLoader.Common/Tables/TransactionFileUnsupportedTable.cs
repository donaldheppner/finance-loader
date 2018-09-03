using Microsoft.WindowsAzure.Storage.Table;

namespace FinanceLoader.Common.Tables
{
    /// <summary>
    /// used to record any uploaded transaction file
    /// </summary>
    public class TransactionFileUnsupportedTable : TableEntity
    {
        public const string TableName = "TransactionFileUnsupported";

        public TransactionFileUnsupportedTable()
        {
        }

        public TransactionFileUnsupportedTable(string userId, string blobName, string blobPath, string originlaFileName) : base(userId, blobName)
        {
            BlobPath = blobPath;
            OriginalFileName = originlaFileName;
        }

        public string UserId => PartitionKey;
        public string FileName => RowKey;

        public string BlobPath { get; set; }
        public string OriginalFileName { get; set; }
    }
}
