using FinanceLoader.Common.Rules;
using FinanceLoader.Common.Tables;
using FinanceLoader.Common.Values;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using static FinanceLoader.Common.AuthenticationUtil;

namespace FinanceLoader.Common
{
    public class ReportOperations
    {
        private readonly ILog _log;

        public ReportOperations(ILog log)
        {
            _log = log;
        }

        public async Task<IEnumerable<TransactionReportValue>> GetReport()
        {
            _log.Info("Getting the report.");

            var reportTransactions = await AzureTableHelper.Query<TransactionReportTable>(TransactionReportTable.TableName,
                AzureTableHelper.GenerateFilterCondition(AzureTableHelper.PartitionKey, AzureTableHelper.QueryComparisons.Equal, NameIdentifier));

            return reportTransactions.Select(r => r.ToValue());
        }

        public async Task<IEnumerable<TransactionReportValue>> QueryReport(string queryString)
        {
            _log.Info("Querying report transactions");

            var query = AzureTableHelper.GenerateFilterCondition(AzureTableHelper.PartitionKey, AzureTableHelper.QueryComparisons.Equal, NameIdentifier);

            var conditions = Condition.CreateConditions(queryString);
            var builtInConditions = Condition.CreateBuildInCondition(conditions);

            // aggregate built-in conditions, if any, with the existing query
            query = builtInConditions == null
                ? query
                : AzureTableHelper.AggregateCondition(AzureTableHelper.TableOperators.And, query, builtInConditions);

            // run the query
            var records = await AzureTableHelper.Query<TransactionReportTable>(TransactionReportTable.TableName, query);
            var values = records.Select(r => r.ToValue()).ToList();

            Condition.FilterRecords(conditions, values);

            return values;
        }

        public async Task<string> DownloadReport()
        {
            _log.Info("Downloading the report");

            var report = await GetReport();
            var result = new StringBuilder();

            result.AppendLine("Date,Description,Debit,Credit,Category,Tags");

            foreach (var line in report)
            {
                result.AppendLine(CsvUtil.WriteLine(
                    line.TransactionDate.ToString(),
                    line.Description,
                    line.Debit.HasValue ? line.Debit.ToString() : string.Empty,
                    line.Credit.HasValue ? line.Credit.ToString() : string.Empty,
                    string.IsNullOrEmpty(line.CategoryOverride) ? line.Category : line.CategoryOverride,
                    string.Join(",", line.Tags == null ? line.TagsOverride : (line.TagsOverride == null ? line.Tags : line.Tags.Concat(line.TagsOverride)))));
            }

            return result.ToString();
        }

        public async Task<RuleConflictReportValue> GetConflictReport()
        {
            _log.Info("Getting the rules that conflicted for a given report");

            var conflicts = await AzureTableHelper.Query<RuleConflictReportTable>(RuleConflictReportTable.TableName,
                AzureTableHelper.GenerateFilterCondition(AzureTableHelper.PartitionKey, AzureTableHelper.QueryComparisons.Equal, NameIdentifier));

            // create conditions based on unique ids
            var uniqueRuleIds = new HashSet<string>();
            var ruleConditions = new List<string>();
            var transactionConditions = new List<string>();
            foreach (var conflict in conflicts)
            {
                foreach (var ruleId in JsonUtil.FromJsonString<string[]>(conflict.MatchedRules))
                {
                    if (uniqueRuleIds.Add(ruleId))
                    {
                        ruleConditions.Add(AzureTableHelper.GenerateFilterCondition(AzureTableHelper.RowKey, AzureTableHelper.QueryComparisons.Equal, ruleId));
                    }
                }
                transactionConditions.Add(AzureTableHelper.GenerateFilterCondition(AzureTableHelper.RowKey, AzureTableHelper.QueryComparisons.Equal, conflict.TransactionId));
            }

            const int conditionBlockSize = 15;

            // get the transactions, in batches of 15
            var transactionsPkCondition =
                AzureTableHelper.GenerateFilterCondition(AzureTableHelper.PartitionKey, AzureTableHelper.QueryComparisons.Equal, NameIdentifier);
            var transactions = new Dictionary<string, TransactionValue>();
            for (var i = 0; i < transactionConditions.Count; i += conditionBlockSize)
            {
                // OR together all the transaction ID conditions
                var condition = AzureTableHelper.AggregateCondition(AzureTableHelper.TableOperators.Or, transactionConditions.Skip(i).Take(conditionBlockSize));
                // AND with the PK condition
                condition = AzureTableHelper.CombineFilters(transactionsPkCondition, AzureTableHelper.TableOperators.And, condition);

                var rows = await AzureTableHelper.Query<TransactionTable>(TransactionTable.TableName, condition);
                foreach (var row in rows)
                {
                    transactions[row.TransactionId] = row.ToValue();
                }
            }

            // get the rules, in batches of 15
            var rulesPkCondition =
                AzureTableHelper.GenerateFilterCondition(AzureTableHelper.PartitionKey, AzureTableHelper.QueryComparisons.Equal, NameIdentifier);
            var rules = new List<RuleValue>();
            for (var i = 0; i < ruleConditions.Count; i += conditionBlockSize)
            {
                // OR together all the rule ID conditions
                var condition = AzureTableHelper.AggregateCondition(AzureTableHelper.TableOperators.Or, ruleConditions.Skip(i).Take(conditionBlockSize));
                // AND with the PK condition
                condition = AzureTableHelper.CombineFilters(rulesPkCondition, AzureTableHelper.TableOperators.And, condition);

                var rows = await AzureTableHelper.Query<RuleTable>(RuleTable.TableName, condition);
                rules.AddRange(rows.Select(r => r.ToValue()));
            }

            // returns the transactions in conflict with associated rule IDs, and all the rules for all referenced rule IDs
            var result = new RuleConflictReportValue
            {
                Conflicts = conflicts.Select(c => new RuleConflictValue
                {
                    Transaction = transactions[c.TransactionId],
                    RuleIds = JsonUtil.FromJsonString<string[]>(c.MatchedRules)
                }).ToArray(),
                Rules = rules.ToArray()
            };

            return result;
        }

        // this function will either generate a new report if an existing report doesn't exist, or update an existing report (within the last month)
        // 1) clean out the old report
        // 2) run rules:
        //  a) load all the rules in memory
        //  b) query/stream all transactions
        //  c) apply the rules to the transaction
        //   c-1) record how many transactions apply to each rule
        //   c-2) record which rule applied to what transaction
        //   c-2a) including rule conflicts
        //  d) aggregate updates (most of the time most transactions won't be updated)
        //  e) update transactions
        public async Task GenerateReport()
        {
            _log.Info("Generating a report");

            // 2) run rules:
            //  a) load all the rules in memory
            var ruleRows = await AzureTableHelper.Query<RuleTable>(RuleTable.TableName,
                AzureTableHelper.GenerateFilterCondition(AzureTableHelper.PartitionKey, AzureTableHelper.QueryComparisons.Equal, NameIdentifier));

            var rules = ruleRows.Select(r => r.ToValue()).Select(TransactionRule.FromValue).ToList();

            //  b) query/stream all transactions
            // rule id, count
            var ruleCount = new Dictionary<string, int>();
            // transaction id, rule ids
            var transactionConflicts = new Dictionary<string, List<string>>();

            const int maxBatchSize = 100;
            var batch = new List<TransactionReportTable>();

            var transactionRows = AzureTableHelper.QueryStream<TransactionTable>(TransactionTable.TableName,
                AzureTableHelper.GenerateFilterCondition(AzureTableHelper.PartitionKey, AzureTableHelper.QueryComparisons.Equal, NameIdentifier));

            await foreach (var row in transactionRows)
            {
                var transaction = Transaction.FromValue(row.ToValue());
                //  c) apply the rules to the transaction
                //   c-1) record how many transactions apply to each rule
                //   c-2) record which rule applied to what transaction
                var appliedRules = transaction.ApplyRules(rules);

                if (appliedRules.Count == 1)
                {
                    if (ruleCount.ContainsKey(appliedRules[0].Id))
                    {
                        ruleCount[appliedRules[0].Id]++;
                    }
                    else
                    {
                        ruleCount[appliedRules[0].Id] = 1;
                    }
                }
                else if (appliedRules.Count > 0)
                {
                    transactionConflicts.Add(transaction.TransactionId, appliedRules.Select(r => r.Id).ToList());
                }

                //  d) aggregate updates (most of the time most transactions won't be updated)
                batch.Add(TransactionReportTable.FromTransaction(NameIdentifier, transaction));
                if (batch.Count == maxBatchSize)
                {
                    //  e) update transactions
                    await AzureTableHelper.InsertOrReplace(TransactionReportTable.TableName, batch);
                    batch.Clear();
                }
            }

            // save last batch
            if (batch.Count > 0)
            {
                await AzureTableHelper.InsertOrReplace(TransactionReportTable.TableName, batch);
            }

            // save rule counts
            // ... clear out the previous rule counts
            var oldRuleReports = await AzureTableHelper.Query<RuleReportTable>(RuleReportTable.TableName,
                AzureTableHelper.GenerateFilterCondition(AzureTableHelper.PartitionKey, AzureTableHelper.QueryComparisons.Equal, NameIdentifier));
            await AzureTableHelper.Delete(RuleReportTable.TableName, oldRuleReports);
            // ... create new rule counts
            var ruleReports = ruleCount.Select(rc => new RuleReportTable(NameIdentifier, rc.Key) { Count = rc.Value }).ToList();
            await AzureTableHelper.Insert(RuleReportTable.TableName, ruleReports);

            // ... clear out the previous rule conflicts
            var oldRuleConflicts = await AzureTableHelper.Query<RuleConflictReportTable>(RuleConflictReportTable.TableName,
                AzureTableHelper.GenerateFilterCondition(AzureTableHelper.PartitionKey, AzureTableHelper.QueryComparisons.Equal, NameIdentifier));
            await AzureTableHelper.Delete(RuleConflictReportTable.TableName, oldRuleConflicts);

            // save rule conflicts
            var ruleConflictReports = transactionConflicts.Select(tc =>
                new RuleConflictReportTable(NameIdentifier, tc.Key)
                {
                    MatchedRules = JsonUtil.ToJsonString(tc.Value)
                }).ToList();
            await AzureTableHelper.Insert(RuleConflictReportTable.TableName, ruleConflictReports);
        }
    }
}
