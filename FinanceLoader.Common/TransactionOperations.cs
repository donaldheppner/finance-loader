using FinanceLoader.Common.Parser;
using FinanceLoader.Common.Rules;
using FinanceLoader.Common.Tables;
using FinanceLoader.Common.Values;
using Microsoft.WindowsAzure.Storage.Table;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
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

        // ^(?<left>.*)\s+(?<operator>and|or|eq)\s+(?<right>.*)$
        private const string LeftGroup = "left";
        private const string OperatorGroup = "operator";
        private const string RightGroup = "right";
        private static readonly string ClauseRegexString =
            $"^(?<{LeftGroup}>.*)\\s+(?<{OperatorGroup}>{string.Join("|", AzureTableHelper.Operators)})\\s+(?<{RightGroup}>.*)$";

        private static readonly Regex ClauseRegex = new Regex(ClauseRegexString);

        private class Condition
        {
            private static readonly string[] QueryableFields =
            {
                nameof(TransactionTable.Description), nameof(TransactionTable.TransactionDate), nameof(TransactionTable.Debit), nameof(TransactionTable.Credit)
            };

            #region Validation

            private static string FindLeft(string left)
            {
                var result = QueryableFields.FirstOrDefault(q => q.Equals(left, StringComparison.OrdinalIgnoreCase));
                if(result == null) throw new ArgumentException($"Field is not queryable: {left}", nameof(left));

                return result;
            }
            private static bool IsValidOperator(string @operator) => AzureTableHelper.Operators.Contains(@operator.ToLowerInvariant());

            private static bool IsValueValid(string left, string value)
            {
                var result = true;

                if (left.Equals(nameof(TransactionTable.TransactionDate), StringComparison.InvariantCultureIgnoreCase))
                {
                    if (!int.TryParse(value, out var x))
                    {
                        result = false;
                    }
                }
                else if (left.Equals(nameof(TransactionValue.Debit), StringComparison.InvariantCultureIgnoreCase) ||
                         left.Equals(nameof(TransactionValue.Credit), StringComparison.InvariantCultureIgnoreCase))
                {
                    if (!double.TryParse(value, out var x))
                    {
                        result = false;
                    }
                }

                return result;
            }

            #endregion

            public Condition(string left, string @operator, string right)
            {
                Left = FindLeft(left);

                if (IsValidOperator(@operator))
                {
                    Operator = @operator.ToLowerInvariant();
                }
                else
                {
                    throw new ArgumentException($"Operator is not valid: {@operator}", nameof(@operator));
                }

                if (IsValueValid(Left, right))
                {
                    Right = right;
                }
                else
                {
                    throw new ArgumentException($"Value: {right} is invalid for field: {Left}");
                }
            }

            public string Left { get; }
            public string Operator { get; }
            public string Right { get; }

            public bool IsBuiltInOperator => AzureTableHelper.BuiltInOperators.Contains(Operator);
            public bool IsStringOperator => AzureTableHelper.StringOperators.Contains(Operator);

            public override string ToString()
            {
                return string.Join(" ", Left, Operator, Right);
            }
        }

        public async Task<IEnumerable<TransactionValue>> QueryTransactions(string queryString)
        {

            _log.Info("Querying transactions");

            var query = TableQuery.GenerateFilterCondition(AzureTableHelper.PartitionKey, QueryComparisons.Equal, NameIdentifier);
            
            var conditions = new List<Condition>();
            foreach (var clause in queryString.Split(new[] { " and " }, StringSplitOptions.RemoveEmptyEntries).Select(s => s.Trim()))
            {
                // separate the conditions supported by table storage from those that we would apply ourselves
                var condition = new Condition(
                    ClauseRegex.Match(clause).Groups[LeftGroup].Value,
                    ClauseRegex.Match(clause).Groups[OperatorGroup].Value,
                    ClauseRegex.Match(clause).Groups[RightGroup].Value);

                conditions.Add(condition);
            }

            var builtInConditions = AzureTableHelper.AggregateCondition(TableOperators.And, conditions.Where(c => c.IsBuiltInOperator).Select(c => c.ToString()));

            // aggregate built-in conditions, if any, with the existing query
            query = builtInConditions == null ? query : AzureTableHelper.AggregateCondition(TableOperators.And, query, builtInConditions);

            // run the query
            var records = await AzureTableHelper.Query<TransactionTable>(TransactionTable.TableName, query);

            // apply the string constraints after the fact
            if (conditions.Any(c => c.IsStringOperator))
            {
                foreach (var stringCondition in conditions.Where(c => c.IsStringOperator))
                {
                    if (stringCondition.Left == nameof(TransactionTable.Description))
                    {
                        switch (stringCondition.Operator)
                        {
                            case AzureTableHelper.StringComparisons.StartsWith:
                                // get rid of everything that doesn't start with...
                                records.RemoveAll(r => !r.Description.StartsWith(stringCondition.Right, StringComparison.InvariantCultureIgnoreCase));
                                break;
                            case AzureTableHelper.StringComparisons.Contains:
                                // get rid of everything that doesn't contain...
                                records.RemoveAll(r => r.Description.IndexOf(stringCondition.Right, StringComparison.InvariantCultureIgnoreCase) == -1);
                                break;
                            case AzureTableHelper.StringComparisons.EndsWith:
                                // get rid of everything that doesn't end with...
                                records.RemoveAll(r => !r.Description.EndsWith(stringCondition.Right, StringComparison.InvariantCultureIgnoreCase));
                                break;
                            default:
                                throw new InvalidOperationException("Invalid string operator");
                        }
                    }
                }
            }

            return records.Select(r => r.ToValue());
        }

        public async Task<IEnumerable<TransactionValue>> ReadTransactions()
        {
            _log.Info("Reading transactions");

            var userCondition = TableQuery.GenerateFilterCondition(AzureTableHelper.PartitionKey, QueryComparisons.Equal, NameIdentifier);

            // limits transactions returned to the last 12 months
            var lastYearCondition = TableQuery.GenerateFilterConditionForInt(nameof(TransactionTable.TransactionDate), QueryComparisons.GreaterThan,
                ParserUtil.GetDate(DateTime.Now.AddMonths(-12)));

            var result = await AzureTableHelper.Query<TransactionTable>(
                TransactionTable.TableName, userCondition, lastYearCondition);

            return result.Select(r => r.ToValue());
        }

        public async Task UpdateTransaction(string id, string category, string[] tags)
        {
            _log.Info($"Updating category and tags for transaction {id}");

            await AzureTableHelper.Merge(TransactionOverrideTable.TableName,
                new TransactionOverrideTable(NameIdentifier, id, category, tags));
        }

        public async Task DeduplicateAndLoad(string userId, TransactionValue[] transactions)
        {
            _log.Info($"Analyzing {transactions.Length} transactions");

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
                        _log.Warning("Processing error, duplicate reported in set but not found with match, possible duplicates in transaction database");
                    }
                }

                if (set.Count > 0)
                {
                    transactionsToLoad.AddRange(set);
                }
            }

            _log.Info($"Found {transactionsToLoad.Count} unique transactions to load of {transactions.Length} provided.");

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

            _log.Info($"Loaded {transactionsToLoad.Count} unique transactions.");
        }

        // returns the item from the proposed values that matches the existing value (excluding the existing value itself)
        public static IEnumerable<TransactionTable> MatchAll(TransactionTable value, List<TransactionTable> collection)
        {
            return collection.Where(p =>
                p.TransactionId != value.TransactionId &&
                p.TransactionDate == value.TransactionDate &&
                p.Description == value.Description && MatchDouble(p.Credit, value.Credit) && MatchDouble(p.Debit, value.Debit));
        }

        private static TransactionValue Match(TransactionTable existing, List<TransactionValue> proposed)
        {
            return proposed.FirstOrDefault(p =>
                p.TransactionDate == existing.TransactionDate &&
                p.Description == existing.Description && MatchDouble((double?)p.Credit, existing.Credit) && MatchDouble((double?)p.Debit, existing.Debit));
        }

        private const double Tolerance = 0.001;

        private static bool MatchDouble(double? one, double? two)
        {
            // if not null and match value
            var result = (one == null && two == null) ||
                   (one != null && two != null && Math.Abs(one.Value - two.Value) < Tolerance);

            // if one is null and the other is 0.00
            // ReSharper disable once ConditionIsAlwaysTrueOrFalse
            result = result || (one == null && two != null && Math.Abs(two.Value - 0.0) < Tolerance);
            // if one is null and the other is 0.00
            // ReSharper disable once ConditionIsAlwaysTrueOrFalse
            result = result || (two == null && one != null && Math.Abs(one.Value - 0.0) < Tolerance);

            return result;
        }

        private string BuildDeduplicationQuery(string userId, IEnumerable<TransactionValue> transactions)
        {
            var transactionQuery = AzureTableHelper.AggregateCondition(TableOperators.Or, transactions.Select(BuildDeduplicationQuery));
            var userIdQuery = TableQuery.GenerateFilterCondition(AzureTableHelper.PartitionKey, QueryComparisons.Equal, userId);

            return TableQuery.CombineFilters(userIdQuery, TableOperators.And, transactionQuery);
        }

        private string BuildDeduplicationQuery(TransactionValue transaction)
        {
            // duplicate transactions are those with a UserId, Transaction Date, Description, Debit and Credit that match
            var queryTerms = new[]
            {
                TableQuery.GenerateFilterConditionForInt(nameof(TransactionTable.TransactionDate),
                    QueryComparisons.Equal, transaction.TransactionDate),
                TableQuery.GenerateFilterCondition(nameof(TransactionTable.Description), QueryComparisons.Equal, transaction.Description),
                GenerateConditionForDouble(nameof(TransactionTable.Debit), (double?)transaction.Debit),
                GenerateConditionForDouble(nameof(TransactionTable.Credit), (double?)transaction.Credit)
            };

            return AzureTableHelper.AggregateCondition(TableOperators.And, queryTerms);
        }

        // treats 0.0 as null
        private string GenerateConditionForDouble(string name, double? value)
        {
            string result;

            if (value == null || Math.Abs(value.Value - 0.0) < Tolerance)
            {
                result = AzureTableHelper.AggregateCondition(TableOperators.Or,
                    TableQuery.GenerateFilterConditionForDouble(name, QueryComparisons.Equal, 0.0),
                    TableQuery.GenerateFilterCondition(name, QueryComparisons.Equal, null));
            }
            else
            {
                result = TableQuery.GenerateFilterConditionForDouble(name, QueryComparisons.Equal, value.Value);
            }

            return result;
        }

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
                {
                    throw new ArgumentException("Transaction length exceeds limit", nameof(transaction));
                }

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

        public async Task QueueTransactions(string userId, string blobName, string originalFileName)
        {
            _log.Info($"Queueing transactions for: {userId} from {blobName}, originally {originalFileName}");
            var parser = ParserFactory.GetParser(originalFileName);

            _log.Verbose($"Retreieved a parser for {blobName}: {parser.GetType().Name}");

            using (var stream = await AzureBlockBlobHelper.GetReadStream(ResourceNames.TransactionsContainer, blobName))
            {
                _log.Verbose($"Reading and queueing transactions for {blobName}");
                // build a series of deduplication messages as a JSON array
                var transactionList = new TransactionList(userId);

                if (parser.TryParse(stream, out var transactions))
                {
                    foreach (var transaction in transactions)
                    {
                        if (!transactionList.TryAddTransaction(transaction))
                        {
                            // post the transactions we have
                            await AzureQueueStorageHelper.QueueMessage(ResourceNames.TransactionRecordsQueue, transactionList.AsJson);
                            _log.Verbose($"Some transactions for {blobName} queued");

                            // start a new list
                            transactionList = new TransactionList(userId, transaction);
                        }
                    }
                }
            }

            _log.Info($"Queueing transactions from {blobName} for {userId} complete");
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
