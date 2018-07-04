using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using FinanceLoader.Functions.Tables;
using FinanceLoader.Functions.Values;
using Microsoft.Azure.WebJobs;
using Microsoft.Azure.WebJobs.Host;
using Microsoft.WindowsAzure.Storage.Table;

namespace FinanceLoader.Functions
{
    public static class ProcessTransactions
    {
        /// <summary>
        /// Takes transactions from the queue, deduplicates them, and loads them into the transactions table
        /// </summary>
        [FunctionName("ProcessTransactions")]
        public static async Task Run([QueueTrigger(ResourceNames.TransactionRecordsQueue, Connection = ResourceNames.StorageConfiguration)]string myQueueItem, TraceWriter log)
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
            var transactionQuery = AzureTableHelper.AggregateCondition(transactions.Select(BuildDeduplicationQuery), TableOperators.Or);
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

            return AzureTableHelper.AggregateCondition(queryTerms, TableOperators.And);
        }

        private static string GenerateConditionForDouble(string name, double? value)
        {
            return value != null
                ? TableQuery.GenerateFilterConditionForDouble(name, QueryComparisons.Equal, value.Value)
                : TableQuery.GenerateFilterCondition(name, QueryComparisons.Equal, null);
        }
    }
}
