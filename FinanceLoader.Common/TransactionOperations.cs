using FinanceLoader.Common.Parser;
using FinanceLoader.Common.Rules;
using FinanceLoader.Common.Tables;
using FinanceLoader.Common.Values;
using Microsoft.WindowsAzure.Storage.Table;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using static FinanceLoader.Common.AuthenticationUtil;

namespace FinanceLoader.Common
{
    public class TransactionOperations
    {
        private readonly ILog _log;

        public TransactionOperations(ILog log)
        {
            _log = log;
        }

        #region Querying

        public async Task<IEnumerable<TransactionValue>> QueryTransactions(string queryString)
        {
            _log.Info("Querying transactions");

            var query = TableQuery.GenerateFilterCondition(AzureTableHelper.PartitionKey, QueryComparisons.Equal, NameIdentifier);

            var conditions = Condition.CreateConditions(queryString);
            var builtInConditions = Condition.CreateBuildInCondition(conditions);

            // aggregate built-in conditions, if any, with the existing query
            query = builtInConditions == null ? query : AzureTableHelper.AggregateCondition(TableOperators.And, query, builtInConditions);

            // run the query
            var records = await AzureTableHelper.Query<TransactionTable>(TransactionTable.TableName, query);
            var values = records.Select(r => r.ToValue()).ToList();

            Condition.FilterRecords(conditions, values);

            return values;
        }

        #endregion

        public async Task<IEnumerable<TransactionValue>> ReadTransactions()
        {
            _log.Info("Reading transactions");

            var userCondition = TableQuery.GenerateFilterCondition(AzureTableHelper.PartitionKey, QueryComparisons.Equal, NameIdentifier);
            var result = await AzureTableHelper.Query<TransactionTable>(TransactionTable.TableName, userCondition);

            return result.Select(r => r.ToValue());
        }

        public async Task UpdateTransaction(string id, string category, string[] tags)
        {
            _log.Info($"Updating category and tags for transaction {id}");

            await AzureTableHelper.Merge(TransactionOverrideTable.TableName,
                new TransactionOverrideTable(NameIdentifier, id, category, tags));
        }

        public async Task LoadTransactions(string userId, IEnumerable<TransactionValue> transactions)
        {
            _log.Info("Loading transactions");

            const int loadBatchSize = 100;

            using (var enumerator = transactions.GetEnumerator())
            {
                while (enumerator.MoveNext())
                {
                    // batch transactions
                    var transactionsToLoad = new List<TransactionValue>(loadBatchSize);
                    var transactionIds = new HashSet<string>();
                    do
                    {
                        var transaction = enumerator.Current;
                        if (transaction == null)
                        {
                            continue;
                        }

                        transaction.UpdateTransactionId();
                        // filters out duplicates within a batch
                        if (transactionIds.Add(transaction.TransactionId))
                        {
                            transactionsToLoad.Add(transaction);
                        }
                    } while (transactionsToLoad.Count < loadBatchSize && enumerator.MoveNext());

                    var tableResults = await AzureTableHelper.InsertOrMerge(TransactionTable.TableName,
                        transactionsToLoad.Select(t => TransactionTable.FromValue(userId, t)).ToList());
                    _log.Info($"{tableResults.Count} results received for {transactionsToLoad.Count} transactions");
                }
            }

            _log.Info("Transactions loaded");
        }

        public async Task LoadTransactions(string userId, string blobName, string originalFileName)
        {
            _log.Info($"Loading transactions for: {userId} from {blobName}, originally {originalFileName}");

            var parser = ParserFactory.GetParser(originalFileName);

            _log.Info($"Retreieved a parser for {blobName}: {parser.GetType().Name}");

            using (var stream = new MemoryStream())
            {
                _log.Verbose($"Downloading blob: {blobName} to stream");

                await AzureBlockBlobHelper.DownloadToStream(stream, ResourceNames.TransactionsContainer, blobName);
                stream.Position = 0;

                _log.Info($"Downloaded blob: {blobName} to stream");

                parser.TryParse(stream, out var transactions);

                _log.Verbose($"Parsed transactions for blob: {blobName}");

                await LoadTransactions(userId, transactions);
            }
        }

        public async Task<List<TransactionValue>> FindMatchingTransactions(RuleValue rule)
        {
            var matchingTransactions = new List<TransactionValue>();
            var transactionRule = TransactionRule.FromValue(rule);

            var transactionRows = AzureTableHelper.QueryStream<TransactionTable>(TransactionTable.TableName,
                TableQuery.GenerateFilterCondition(AzureTableHelper.PartitionKey, QueryComparisons.Equal, NameIdentifier));

            var enumerator = await transactionRows.GetAsyncEnumeratorAsync();
            while (await enumerator.MoveNextAsync())
            {
                var transactionValue = enumerator.Current.ToValue();
                if (transactionRule.IsMatch(Transaction.FromValue(transactionValue)))
                {
                    matchingTransactions.Add(transactionValue);
                    if (matchingTransactions.Count > 100) // matches up to 100 transactions
                    {
                        break;
                    }
                }
            }
            return matchingTransactions;
        }

        /// <summary>
        /// Determines if we have a parser for this file, returns true if a parser was found for the file, otherwise false
        /// </summary>
        public async Task<bool> SaveTransactionFile(Stream stream, string originalFileName)
        {
            bool result;

            if (ParserFactory.HasParser(originalFileName))
            {
                // the file format is supported, write the blob to the transactions collection
                var blobName = Guid.NewGuid().ToString("N");
                await WriteBlob(ResourceNames.TransactionsContainer, blobName, stream);

                _log.Info(
                    $"Validated transaction blob uploded: {ResourceNames.TransactionsContainer}/{blobName}");

                // record the blob reference in a table
                var tableResult = await AzureTableHelper.Insert(TransactionFileTable.TableName,
                    new TransactionFileTable(NameIdentifier, blobName,
                        originalFileName));

                _log.Info($"Recorded uploaded transaction file: {tableResult.HttpStatusCode}");

                // queue a message
                await AzureQueueStorageHelper.QueueMessage(ResourceNames.TransactionFilesQueue,
                    JsonUtil.ToJsonString(new TransactionFileMessageValue(NameIdentifier,
                        blobName, originalFileName)));

                _log.Info($"Queued message to process transaction: {tableResult.HttpStatusCode}");

                result = true;
            }
            else
            {
                _log.Warning("Format not supported");

                // the file format is NOT supported, write the blob to the transactionsUnsupported collection
                var blobName = Guid.NewGuid().ToString("N");
                await WriteBlob(ResourceNames.TransactionsUnsupportedContainer, blobName, stream);

                _log.Info(
                    $"Unsupported transaction blob uploded: {ResourceNames.TransactionsUnsupportedContainer}/{blobName}");

                // record the blob reference in the unsupported table
                var tableResult = await AzureTableHelper.Insert(TransactionFileUnsupportedTable.TableName,
                    new TransactionFileTable(NameIdentifier, blobName,
                        originalFileName));

                _log.Info($"Recorded uploaded unsupported transaction file: {tableResult.HttpStatusCode}");

                result = false;
            }

            return result;
        }

        private async Task WriteBlob(string containerName, string blobName, Stream stream)
        {
            using (var blobStream = await AzureBlockBlobHelper.GetWriteStream(containerName, blobName))
            {
                await stream.CopyToAsync(blobStream);
            }
        }
    }
}
