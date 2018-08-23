using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Threading.Tasks;
using FinanceLoader.Common;
using FinanceLoader.Common.Parser;
using FinanceLoader.Common.Rules;
using FinanceLoader.Common.Tables;
using FinanceLoader.Common.Values;
using Microsoft.Azure.WebJobs;
using Microsoft.Azure.WebJobs.Extensions.Http;
using Microsoft.Azure.WebJobs.Host;
using Microsoft.WindowsAzure.Storage.Table;
using Newtonsoft.Json;

using static FinanceLoader.Functions.FunctionsUtil;
using static FinanceLoader.Functions.AuthenticationUtil;

namespace FinanceLoader.Functions
{
    public static class TransactionFunctions
    {
        private const string AllowedMethods = "GET, PUT, POST, OPTIONS";

        [FunctionName("TransactionsPreFlight")]
        public static HttpResponseMessage PreFlight(
            [HttpTrigger(AuthorizationLevel.Anonymous, "options", Route = "transaction/{*any}")] HttpRequestMessage req,
            TraceWriter log)
        {
            return CreateResponse(req, HttpStatusCode.OK, allowedMethods: AllowedMethods);
        }

        #region Transaction CRUD

        [FunctionName("ReadTransactions")]
        public static async Task<HttpResponseMessage> ReadTransactions([HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = "transaction")]HttpRequestMessage req, TraceWriter log)
        {
            if (IsNotAuthenticated(req, log, out var res)) return res;

            log.Info("Reading transactions");

            var result = await AzureTableHelper.Query<TransactionTable>(
                TransactionTable.TableName,
                TableQuery.GenerateFilterCondition(AzureTableHelper.PartitionKey, QueryComparisons.Equal, NameIdentifier));
            return CreateResponse(req, HttpStatusCode.OK, result.Select(t => t.ToValue()));
        }

        public class TransactionOverrideValue
        {
            [JsonProperty("category")]
            public string CategoryOverride { get; set; }

            [JsonProperty("tags")]
            public string[] TagsOverride { get; set; }
        }

        [FunctionName("UpdateTransaction")]
        public static async Task<HttpResponseMessage> UpdateTransaction([HttpTrigger(AuthorizationLevel.Anonymous, "put", Route = "transaction/{id}")]HttpRequestMessage req, TraceWriter log, string id)
        {
            if (IsNotAuthenticated(req, log, out var res)) return res;

            var overrides = await req.Content.ReadAsAsync<TransactionOverrideValue>();

            var result = await AzureTableHelper.Merge(TransactionOverrideTable.TableName,
                new TransactionOverrideTable(NameIdentifier, id, overrides.CategoryOverride, overrides.TagsOverride));

            return CreateResponse(req, result.HttpStatusCode);
        }

        #endregion

        #region Process Transactions (Queue Trigger) Deduplicate and Load

        /// <summary>
        /// Takes transactions from the queue, deduplicates them, and loads them into the transactions table
        /// </summary>
        [FunctionName("ProcessTransactions")]
        public static async Task ProcessTransactions([QueueTrigger(ResourceNames.TransactionRecordsQueue, Connection = ResourceNames.StorageConfiguration)]string myQueueItem, TraceWriter log)
        {
            log.Info("Deduplicating and loading transactions");

            var userTransactionValues = JsonUtil.FromJsonString<UserTransactionsValue>(myQueueItem);
            var userId = userTransactionValues.UserId;

            await DeduplicateAndLoad(userId, userTransactionValues.Transactions, log);
        }

        private static async Task DeduplicateAndLoad(string userId, TransactionValue[] transactions, TraceWriter log)
        {
            log.Info($"Analyzing {transactions.Length} transactions");

            const int queryBatchSize = 5;
            const int loadBatchSize = 100;

            List<TransactionValue> transactionsToLoad = new List<TransactionValue>();

            for (int i = 0; i < transactions.Length; i += queryBatchSize)
            {
                // using a bunch of OR conditions, query in <queryBatchSize> chunks for duplicates
                List<TransactionValue> set = transactions.Skip(i).Take(queryBatchSize).ToList();
                string query = BuildDeduplicationQuery(userId, set);

                var result = await AzureTableHelper.Query<TransactionTable>(TransactionTable.TableName, query);
                foreach (var transaction in result)
                {
                    // what value from set of <queryBatchSize> matches the query result?
                    TransactionValue duplicate = Match(transaction, set);
                    if (duplicate != null)
                    {
                        set.Remove(duplicate);
                    }
                    else
                    {
                        log.Warning("Processing error, duplicate reported in set but not found with match, possible duplicates in transaction database");
                    }
                }

                if (set.Count > 0)
                {
                    transactionsToLoad.AddRange(set);
                }
            }

            log.Info($"Found {transactionsToLoad.Count} unique transactions to load of {transactions.Length} provided.");

            // generate IDs for all the transactions to load
            foreach (var transactionValue in transactionsToLoad)
            {
                transactionValue.TransactionId = Guid.NewGuid().ToString("N");
            }

            // load the transactions
            if (transactionsToLoad.Count > 0)
            {
                for (var i = 0; i < transactionsToLoad.Count; i += loadBatchSize)
                {
                    await AzureTableHelper.Insert(TransactionTable.TableName,
                        transactionsToLoad.Skip(i).Take(loadBatchSize).Select(t => TransactionTable.FromValue(userId, t)).ToList());
                }
            }

            log.Info($"Loaded {transactionsToLoad.Count} unique transactions.");
        }

        // returns the item from the proposed values that matches the existing value
        private static TransactionValue Match(TransactionTable existing, List<TransactionValue> proposed)
        {
            return proposed.FirstOrDefault(p =>
                p.TransactionDate == existing.TransactionDate &&
                p.Description == existing.Description &&
                MatchDouble((double?)p.Credit, existing.Credit) &&
                MatchDouble((double?)p.Debit, existing.Debit));
        }

        private static bool MatchDouble(double? one, double? two)
        {
            const double tolerance = 0.001;
            return (one == null && two == null) ||
                   (one != null && two != null && Math.Abs(one.Value - two.Value) < tolerance);
        }

        private static string BuildDeduplicationQuery(string userId, IEnumerable<TransactionValue> transactions)
        {
            var transactionQuery = AzureTableHelper.AggregateCondition(TableOperators.Or, transactions.Select(BuildDeduplicationQuery));
            var userIdQuery = TableQuery.GenerateFilterCondition(AzureTableHelper.PartitionKey, QueryComparisons.Equal, userId);

            return TableQuery.CombineFilters(userIdQuery, TableOperators.And, transactionQuery);
        }

        private static string BuildDeduplicationQuery(TransactionValue transaction)
        {
            // duplicate transactions are those with a UserId, Transaction Date, Description, Debit and Credit that match
            var queryTerms = new[]
            {
                TableQuery.GenerateFilterConditionForInt(nameof(TransactionTable.TransactionDate),
                    QueryComparisons.Equal, transaction.TransactionDate),
                TableQuery.GenerateFilterCondition(nameof(TransactionTable.Description), QueryComparisons.Equal,
                    transaction.Description),
                GenerateConditionForDouble(nameof(TransactionTable.Debit), (double?)transaction.Debit),
                GenerateConditionForDouble(nameof(TransactionTable.Credit), (double?)transaction.Credit)
            };

            return AzureTableHelper.AggregateCondition(TableOperators.And, queryTerms);
        }

        private static string GenerateConditionForDouble(string name, double? value)
        {
            return value != null
                ? TableQuery.GenerateFilterConditionForDouble(name, QueryComparisons.Equal, value.Value)
                : TableQuery.GenerateFilterCondition(name, QueryComparisons.Equal, null);
        }

        #endregion

        #region Queue Transactions (Queue Trigger) Puts raw records in queue

        /// <summary>
        /// Aggregates transactions into sets whose total serialized length does not exceed the limit of a queue message
        /// </summary>
        private class TransactionList
        {
            private const int CharLimit = 8 * 1024; // 8K characters is well below the 64KB limit on queue messages; UTF-8 characters can be up to 4 bytes

            private readonly List<string> _transactions = new List<string>();
            private int _transactionLength;

            private readonly string _userId;

            public TransactionList(string userId)
            {
                _userId = userId;
            }

            public TransactionList(string userId, TransactionValue transactionValue) : this(userId)
            {
                TryAddTransaction(transactionValue);
            }

            public bool TryAddTransaction(TransactionValue transactionValue)
            {
                var transaction = JsonUtil.ToJsonString(transactionValue);

                if (transaction.Length > CharLimit - 2)
                    throw new ArgumentException("Transaction length exceeds limit", nameof(transaction));

                bool result;

                // the length of this transaction plus all previous transactions must be less than the limit less the # transactions -1 (for commas) less 2 (for square brackets)
                //[{value},{value}]
                if (_transactionLength + transaction.Length <= CharLimit - _transactions.Count - 1 - 2)
                {
                    _transactions.Add(transaction);
                    _transactionLength += transaction.Length;
                    result = true;
                }
                else
                {
                    result = false;
                }

                return result;
            }

            public string AsJson => $"{{\"userId\":\"{_userId}\",\"transactions\":[{string.Join(",", _transactions)}]}}"; // produces {"userId":"<userId>","transactions":[t1,t2,t3]}

            public bool IsEmpty => _transactions.Count == 0;
        }

        [FunctionName("QueueTransactions")]
        public static async Task QueueTransactions([QueueTrigger(ResourceNames.TransactionFilesQueue, Connection = ResourceNames.StorageConfiguration)]string transactionFileMessage, TraceWriter log)
        {
            log.Info($"Processing transaction file from queue: {transactionFileMessage}");

            var message = JsonUtil.FromJsonString<TransactionFileMessageValue>(transactionFileMessage);

            using (var stream =
                await AzureBlockBlobHelper.GetReadStream(ResourceNames.TransactionsContainer, message.BlobName))
            {
                using (var reader = new StreamReader(stream))
                {
                    var lineOne = await reader.ReadLineAsync();
                    var lineTwo = await reader.ReadLineAsync();

                    var parser = ParserFactory.GetParser(lineOne, lineTwo);
                    // TODO: Just write this to the poison queue
                    if (parser == null) throw new InvalidOperationException($"Could not find parser for file: {message.BlobName}");

                    // build a series of deduplication messages as a JSON array
                    var transactionList = new TransactionList(message.UserId);

                    // if no header, handle the first line
                    if (!parser.HasHeader)
                    {
                        transactionList.TryAddTransaction(parser.ParseTransaction(lineOne));
                    }

                    // handle the second line
                    if (!transactionList.TryAddTransaction(parser.ParseTransaction(lineTwo)))
                    {
                        throw new InvalidOperationException("The first and/or second transactions exceed the message limit");
                    }

                    while (!reader.EndOfStream)
                    {
                        var line = await reader.ReadLineAsync();
                        if (string.IsNullOrEmpty(line)) continue;   // gracefully handle blank lines; it happens (especially at the end of files)

                        var transaction = parser.ParseTransaction(line);
                        if (!transactionList.TryAddTransaction(transaction))
                        {
                            // post the transactions we have
                            await AzureQueueStorageHelper.QueueMessage(ResourceNames.TransactionRecordsQueue, transactionList.AsJson);

                            // start a new list
                            transactionList = new TransactionList(message.UserId, transaction);
                        }
                    }

                    // post the last set of transactions if there are any
                    if (!transactionList.IsEmpty)
                    {
                        await AzureQueueStorageHelper.QueueMessage(ResourceNames.TransactionRecordsQueue, transactionList.AsJson);
                    }
                }
            }

            log.Info($"Processing message: {transactionFileMessage} complete");
        }

        #endregion

        #region Test Rule

        [FunctionName("TestRule")]
        public static async Task<HttpResponseMessage> TestRule(
            [HttpTrigger(AuthorizationLevel.Anonymous, "post", Route = "transaction/testRule")] HttpRequestMessage req,
            TraceWriter log)
        {
            if (IsNotAuthenticated(req, log, out var res)) return res;

            var rule = await req.Content.ReadAsAsync<RuleValue>();
            var matchingTransactions = new List<TransactionValue>();

            if (RuleFunctions.IsValid(req, rule, out var result))
            {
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
                        if (matchingTransactions.Count > 100)   // matches up to 100 transactions
                        {
                            break;
                        }
                    }
                }

                result = CreateResponse(req, HttpStatusCode.OK, matchingTransactions);
            }

            return result;
        }

        #endregion

        [FunctionName("LoadTransactions")]
        public static async Task<HttpResponseMessage> Run([HttpTrigger(AuthorizationLevel.Anonymous, "post", Route = "transaction")]HttpRequestMessage req, TraceWriter log)
        {
            if (IsNotAuthenticated(req, log, out var res)) return res;

            log.Info("Saving transaction upload");

            HttpResponseMessage result;

            if (req.Content.IsMimeMultipartContent())
            {
                var provider = new MultipartMemoryStreamProvider();
                await req.Content.ReadAsMultipartAsync(provider);

                if (provider.Contents.Count == 0)
                {
                    result = req.CreateErrorResponse(HttpStatusCode.BadRequest, "No content found in request");
                }
                else
                {
                    result = null;
                    foreach (var file in provider.Contents)
                    {
                        if (file.Headers.ContentLength > 5 * 1024 * 1024)
                        {
                            result = req.CreateErrorResponse(HttpStatusCode.BadRequest, "File too large");
                            break;
                        }
                        var originalFileName = file.Headers.ContentDisposition.FileName;
                        log.Info($"filename is: {originalFileName}");

                        var stream = await file.ReadAsStreamAsync();
                        var reader = new StreamReader(stream);

                        // read the first two lines
                        var lineOne = await reader.ReadLineAsync();
                        var lineTwo = await reader.ReadLineAsync();

                        // get the parser
                        var parser = ParserFactory.GetParser(lineOne, lineTwo);

                        if (parser != null)
                        {
                            // the file format is supported, write the blob to the transactions collection
                            var blobName = Guid.NewGuid().ToString("N");
                            await WriteBlob(ResourceNames.TransactionsContainer, blobName, lineOne, lineTwo, reader);

                            log.Info(
                                $"Validated transaction blob uploded: {ResourceNames.TransactionsContainer}/{blobName}");

                            // record the blob reference in a table
                            var tableResult = await AzureTableHelper.Insert(TransactionFileTable.TableName,
                                new TransactionFileTable(NameIdentifier, blobName,
                                    originalFileName));

                            log.Info($"Recorded uploaded transaction file: {tableResult.HttpStatusCode}");

                            // queue a message
                            await AzureQueueStorageHelper.QueueMessage(ResourceNames.TransactionFilesQueue,
                                JsonUtil.ToJsonString(new TransactionFileMessageValue(NameIdentifier,
                                    blobName)));

                            log.Info($"Queued message to process transaction: {tableResult.HttpStatusCode}");

                            result = CreateResponse(req, HttpStatusCode.Accepted);
                        }
                        else
                        {
                            log.Warning("Format not supported");

                            // the file format is NOT supported, write the blob to the transactionsUnsupported collection
                            var blobName = Guid.NewGuid().ToString("N");
                            await WriteBlob(ResourceNames.TransactionsUnsupportedContainer, blobName, lineOne, lineTwo,
                                reader);

                            log.Info(
                                $"Unsupported transaction blob uploded: {ResourceNames.TransactionsUnsupportedContainer}/{blobName}");

                            // record the blob reference in the unsupported table
                            var tableResult = await AzureTableHelper.Insert(TransactionFileUnsupportedTable.TableName,
                                new TransactionFileTable(NameIdentifier, blobName,
                                    originalFileName));

                            log.Info($"Recorded uploaded unsupported transaction file: {tableResult.HttpStatusCode}");

                            result = req.CreateErrorResponse(HttpStatusCode.BadRequest, "Format not supported");
                        }
                    }
                }
            }
            else
            {
                result = req.CreateErrorResponse(HttpStatusCode.BadRequest, "Only mime multipart requests accepted");
            }

            return result;
        }

        private static async Task WriteBlob(string containerName, string blobName, string lineOne, string lineTwo, StreamReader reader)
        {
            using (var blobStream = await AzureBlockBlobHelper.GetWriteStream(containerName, blobName))
            {
                using (var blobStreamStream = new StreamWriter(blobStream))
                {
                    // write the first two lines, earlier read
                    await blobStreamStream.WriteLineAsync(lineOne);
                    await blobStreamStream.WriteLineAsync(lineTwo);
                    while (!reader.EndOfStream)
                    {
                        var line = await reader.ReadLineAsync();
                        await blobStreamStream.WriteLineAsync(line);
                    }

                    await blobStreamStream.FlushAsync();
                }
            }
        }

    }
}
