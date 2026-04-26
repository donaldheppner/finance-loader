namespace FinanceLoader.Common.Tables
{
    /// <summary>
    /// used to record any uploaded transaction file that wasn't supported
    /// </summary>
    public class TransactionFileUnsupportedTable : AbstractTableEntity
    {
        public const string TableName = "TransactionFileUnsupported";

        public TransactionFileUnsupportedTable() { }

        public TransactionFileUnsupportedTable(string userId, string blobName, string blobPath, string originalFileName) : base(userId, blobName)
        {
            BlobPath = blobPath;
            OriginalFileName = originalFileName;
        }

        public string UserId => PartitionKey;
        public string FileName => RowKey;

        public string BlobPath { get; set; }
        public string OriginalFileName { get; set; }
    }
}
