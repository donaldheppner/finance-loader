namespace FinanceLoader.Functions
{
    internal static class ResourceNames
    {
        public const string StorageConfiguration = "AzureWebJobsStorage";
        public const string TransactionsContainer = "transactions";
        public const string TransactionsUnsupportedContainer = "transactions-unsupported";
        public const string TransactionFilesQueue = "transaction-files";
        public const string TransactionRecordsQueue = "transaction-records";
    }
}
