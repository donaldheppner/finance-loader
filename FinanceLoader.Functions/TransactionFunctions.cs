using System;
using System.Collections.Async;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Threading.Tasks;
using FinanceLoader.Functions.Parser;
using FinanceLoader.Functions.Rules;
using FinanceLoader.Functions.Tables;
using FinanceLoader.Functions.Values;
using Microsoft.Azure.WebJobs;
using Microsoft.Azure.WebJobs.Extensions.Http;
using Microsoft.Azure.WebJobs.Host;
using Microsoft.WindowsAzure.Storage.Table;
using Newtonsoft.Json;

namespace FinanceLoader.Functions
{
    public static class TransactionFunctions
    {
        #region Transaction CRUD

        [FunctionName("ReadTransactions")]
        public static async Task<HttpResponseMessage> ReadTransactions([HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = "transaction")]HttpRequestMessage req, TraceWriter log)
        {
            log.Info("Reading transactions");

            var result = await AzureTableHelper.Query<TransactionTable>(
                TransactionTable.TableName,
                TableQuery.GenerateFilterCondition(AzureTableHelper.PartitionKey, QueryComparisons.Equal, AuthenticationUtil.NameIdentifier));
            return req.CreateResponse(HttpStatusCode.OK, result.Select(t => t.ToValue()));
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
            var overrides = await req.Content.ReadAsAsync<TransactionOverrideValue>();

            var result = await AzureTableHelper.Merge(TransactionOverrideTable.TableName,
                new TransactionOverrideTable(AuthenticationUtil.NameIdentifier, id, overrides.CategoryOverride, overrides.TagsOverride));

            return req.CreateResponse((HttpStatusCode)result.HttpStatusCode);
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

        #region Generate Report

        // this function will either generate a new report if an existing report doesn't exist, or update an existing report (within the last month)
        // 1) create a new report
        // 2) run rules:
        //  a) load all the rules in memory
        //  b) query/stream all transactions
        //  c) apply the rules to the transaction
        //   c-1) record how many transactions apply to each rule
        //   c-2) record which ruled applied to what transaction
        //   c-2a) including rule conflicts
        //  d) aggregate updates (most of the time most transactions won't be updated)
        //  e) update transactions
        [FunctionName("GenerateReport")]
        public static async Task<HttpResponseMessage> GenerateReport([HttpTrigger(AuthorizationLevel.Anonymous, "get", "post", Route = null)]HttpRequestMessage req, TraceWriter log)
        {
            log.Info("Generating a report");

            // 1) create a new report
            var reportId = AzureTableHelper.NewId;
            await AzureTableHelper.Insert(ReportTable.TableName, new ReportTable(AuthenticationUtil.NameIdentifier, reportId));

            // 2) run rules:
            //  a) load all the rules in memory
            var ruleRows = await AzureTableHelper.Query<RuleTable>(RuleTable.TableName,
                TableQuery.GenerateFilterCondition(AzureTableHelper.PartitionKey, QueryComparisons.Equal, AuthenticationUtil.NameIdentifier));

            var rules = ruleRows.Select(r => r.ToValue()).Select(BuildTransactionRule).ToList();

            //  b) query/stream all transactions
            // rule id, count
            var ruleCount = new Dictionary<string, int>();
            // transaction id, rule ids
            var transactionConflicts = new Dictionary<string, List<string>>();

            const int maxBatchSize = 100;
            var batch = new List<TransactionReportTable>();

            var transactionRows = AzureTableHelper.QueryStream<TransactionTable>(TransactionTable.TableName,
                TableQuery.GenerateFilterCondition(AzureTableHelper.PartitionKey, QueryComparisons.Equal, AuthenticationUtil.NameIdentifier));

            async Task ProcessTransaction(TransactionTable row)
            {
                var transaction = BuildTransaction(row.ToValue());
                //  c) apply the rules to the transaction
                //   c-1) record how many transactions apply to each rule
                //   c-2) record which ruled applied to what transaction
                var appliedRules = transaction.ApplyRules(rules);

                if (appliedRules.Count == 1)
                {
                    if (ruleCount.ContainsKey(appliedRules[0].Id)) ruleCount[appliedRules[0].Id]++;
                    else ruleCount[appliedRules[0].Id] = 1;
                }
                else if (appliedRules.Count > 0)
                {
                    transactionConflicts.Add(transaction.TransactionId, appliedRules.Select(r => r.Id).ToList());
                }

                //  d) aggregate updates (most of the time most transactions won't be updated)
                batch.Add(TransactionReportTable.FromTransaction(AuthenticationUtil.NameIdentifier, reportId, transaction));
                if (batch.Count == maxBatchSize)
                {
                    //  e) update transactions
                    await AzureTableHelper.Insert(TransactionReportTable.TableName, batch);
                    batch.Clear();
                }
            }

            await transactionRows.ForEachAsync(ProcessTransaction);

            // save last batch
            if (batch.Count > 0)
            {
                await AzureTableHelper.Insert(TransactionReportTable.TableName, batch);
            }

            // save rule counts
            var ruleReports = ruleCount.Select(rc => new RuleReportTable(AuthenticationUtil.NameIdentifier, reportId, rc.Key) { Count = rc.Value }).ToList();
            await AzureTableHelper.Insert(RuleReportTable.TableName, ruleReports);

            // save rule conflicts
            var ruleConflictReports = transactionConflicts.Select(tc =>
                new RuleConflictReportTable(AuthenticationUtil.NameIdentifier, reportId, tc.Key)
                {
                    MatchedRules = JsonUtil.ToJsonString(tc.Value)
                }).ToList();
            await AzureTableHelper.Insert(RuleConflictReportTable.TableName, ruleConflictReports);

            return req.CreateResponse(HttpStatusCode.OK);
        }

        private static Transaction BuildTransaction(TransactionValue transaction)
        {
            return new Transaction
            {
                TransactionId = transaction.TransactionId,
                TransactionDate = transaction.TransactionDate,
                Description = transaction.Description,
                Credit = transaction.Credit,
                Debit = transaction.Debit,
                Balance = transaction.Balance,
                Source = transaction.Source,
                CategoryOverride = transaction.CategoryOverride,
                TagsOverride = transaction.TagsOverride?.ToList() ?? new List<string>()
            };
        }

        private static TransactionRule BuildTransactionRule(RuleValue rule)
        {
            return new TransactionRule(rule.RuleId, rule.Description, rule.Category, rule.Tags)
            {
                NotDescription = rule.NotDescription,
                Precedence = rule.Precendence ?? TransactionRule.DefaultPrecedence,
                Source = rule.Source,
                Credit = BuildValueRule(rule.Credit),
                Debit = BuildValueRule(rule.Debit),
                Balance = BuildValueRule(rule.Balance)
            };
        }

        private static ValueRule BuildValueRule(ValueConstraintValue value)
        {
            return value == null ? null : new ValueRule(value.Min, value.Max, value.Value);
        }

        #endregion

        #region Test Rule

        [FunctionName("TestRule")]
        public static async Task<HttpResponseMessage> TestRule(
            [HttpTrigger(AuthorizationLevel.Anonymous, "post", Route = "transaction/testRule")] HttpRequestMessage req,
            TraceWriter log)
        {
            var rule = await req.Content.ReadAsAsync<RuleValue>();
            var matchingTransactions = new List<TransactionValue>();

            if (RuleFunctions.IsValid(req, rule, out var result))
            {
                var transactionRule = BuildTransactionRule(rule);

                var transactionRows = AzureTableHelper.QueryStream<TransactionTable>(TransactionTable.TableName,
                    TableQuery.GenerateFilterCondition(AzureTableHelper.PartitionKey, QueryComparisons.Equal, AuthenticationUtil.NameIdentifier));

                var enumerator = await transactionRows.GetAsyncEnumeratorAsync();
                while (await enumerator.MoveNextAsync())
                {
                    var transactionValue = enumerator.Current.ToValue();
                    if (transactionRule.IsMatch(BuildTransaction(transactionValue)))
                    {
                        matchingTransactions.Add(transactionValue);
                        if (matchingTransactions.Count > 100)   // matches up to 100 transactions
                        {
                            break;
                        }
                    }
                }

                result = req.CreateResponse(HttpStatusCode.OK, matchingTransactions);
            }

            return result;
        }

        #endregion
    }
}
