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

        #region Querying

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
                if (result == null)
                {
                    throw new ArgumentException($"Field is not queryable: {left}", nameof(left));
                }

                return result;
            }
            private static bool IsValidOperator(string @operator) => AzureTableHelper.Operators.Contains(@operator.ToLowerInvariant());

            private static bool IsValueValid(string left, string value)
            {
                var result = true;

                if (left.Equals(nameof(TransactionTable.TransactionDate), StringComparison.InvariantCultureIgnoreCase))
                {
                    if (!int.TryParse(value, out var _))
                    {
                        result = false;
                    }
                }
                else if (left.Equals(nameof(TransactionValue.Debit), StringComparison.InvariantCultureIgnoreCase) ||
                         left.Equals(nameof(TransactionValue.Credit), StringComparison.InvariantCultureIgnoreCase))
                {
                    if (!double.TryParse(value, out var _))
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
