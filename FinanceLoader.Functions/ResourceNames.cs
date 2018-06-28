namespace FinanceLoader.Functions
{
    internal static class ResourceNames
    {
        public const string StorageConfiguration = "AzureWebJobsStorage";

        /// <summary>
        /// For transaction files that are uploaded and supported (stored raw)
        /// </summary>
        public const string TransactionsContainer = "transactions";

        /// <summary>
        /// For uploaded transaction files that aren't supported by the available parsers
        /// </summary>
        public const string TransactionsUnsupportedContainer = "transactions-unsupported";

        /// <summary>
        /// For files that need to be processed
        /// </summary>
        public const string TransactionFilesQueue = "transaction-files";

        /// <summary>
        /// For records that need to be loaded
        /// </summary>
        public const string TransactionRecordsQueue = "transaction-records";
    }
}
