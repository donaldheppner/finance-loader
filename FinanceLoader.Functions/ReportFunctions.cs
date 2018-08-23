using System.Collections.Async;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Threading.Tasks;
using FinanceLoader.Common;
using FinanceLoader.Common.Rules;
using FinanceLoader.Common.Tables;
using FinanceLoader.Common.Values;
using Microsoft.Azure.WebJobs;
using Microsoft.Azure.WebJobs.Extensions.Http;
using Microsoft.Azure.WebJobs.Host;
using Microsoft.WindowsAzure.Storage.Table;

using static FinanceLoader.Functions.FunctionsUtil;
using static FinanceLoader.Functions.AuthenticationUtil;

namespace FinanceLoader.Functions
{
    public static class ReportFunctions
    {
        private const string AllowedMethods = "GET, POST, OPTIONS";

        [FunctionName("ReportPreFlight")]
        public static HttpResponseMessage PreFlight(
            [HttpTrigger(AuthorizationLevel.Anonymous, "options", Route = "report/{*any}")] HttpRequestMessage req,
            TraceWriter log)
        {
            return CreateResponse(req, HttpStatusCode.OK, allowedMethods: AllowedMethods);
        }

        [FunctionName("GetReports")]
        public static async Task<HttpResponseMessage> GetReports([HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = "report")]HttpRequestMessage req, TraceWriter log)
        {
            if (IsNotAuthenticated(req, log, out var res)) return res;

            log.Info("Getting a list of available reports");

            var reports = await AzureTableHelper.Query<ReportTable>(ReportTable.TableName,
                TableQuery.GenerateFilterCondition(AzureTableHelper.PartitionKey, QueryComparisons.Equal, NameIdentifier));

            return CreateResponse(req, HttpStatusCode.OK, reports.Select(r => r.ToValue()));
        }

        [FunctionName("GetReport")]
        public static async Task<HttpResponseMessage> GetReport([HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = "report/{id}")]HttpRequestMessage req, TraceWriter log, string id)
        {
            if (IsNotAuthenticated(req, log, out var res)) return res;

            log.Info("Getting a report");

            return CreateResponse(req, HttpStatusCode.OK, await GetReportValue(id));
        }

        private static async Task<IEnumerable<TransactionReportValue>> GetReportValue(string id)
        {
            var reportTransactions = await AzureTableHelper.Query<TransactionReportTable>(TransactionReportTable.TableName,
                TableQuery.GenerateFilterCondition(AzureTableHelper.PartitionKey, QueryComparisons.Equal, AbstractReportTable.GetPartitionKey(NameIdentifier, id)));

            return reportTransactions.Select(r => r.ToValue());
        }

        [FunctionName("GetRuleConflictReport")]
        public static async Task<HttpResponseMessage> GetReportConflicts([HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = "report/{id}/conflict")]HttpRequestMessage req, TraceWriter log, string id)
        {
            if (IsNotAuthenticated(req, log, out var res)) return res;

            log.Info("Getting the rules that conflicted for a given report");

            var conflicts = await AzureTableHelper.Query<RuleConflictReportTable>(RuleConflictReportTable.TableName,
                TableQuery.GenerateFilterCondition(AzureTableHelper.PartitionKey, QueryComparisons.Equal, AbstractReportTable.GetPartitionKey(NameIdentifier, id)));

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
                        ruleConditions.Add(TableQuery.GenerateFilterCondition(AzureTableHelper.RowKey, QueryComparisons.Equal, ruleId));
                    }
                }
                transactionConditions.Add(TableQuery.GenerateFilterCondition(AzureTableHelper.RowKey, QueryComparisons.Equal, conflict.TransactionId));
            }

            const int conditionBlockSize = 15;
            // get the transactions, in batches of 15
            string transactionsPkCondition =
                TableQuery.GenerateFilterCondition(AzureTableHelper.PartitionKey, QueryComparisons.Equal, NameIdentifier);
            var transactions = new Dictionary<string, TransactionValue>();
            for (var i = 0; i < transactionConditions.Count; i += conditionBlockSize)
            {
                // OR together all the transaction ID conditions
                var condition = AzureTableHelper.AggregateCondition(TableOperators.Or, transactionConditions.Skip(i).Take(conditionBlockSize));
                // AND with the PK condition
                condition = TableQuery.CombineFilters(transactionsPkCondition, TableOperators.And, condition);

                var rows = await AzureTableHelper.Query<TransactionTable>(TransactionTable.TableName, condition);
                foreach (var row in rows)
                {
                    transactions[row.TransactionId] = row.ToValue();
                }
            }

            // get the rules, in batches of 15
            string rulesPkCondition =
                TableQuery.GenerateFilterCondition(AzureTableHelper.PartitionKey, QueryComparisons.Equal, NameIdentifier);
            var rules = new List<RuleValue>();
            for (var i = 0; i < ruleConditions.Count; i += conditionBlockSize)
            {
                // OR together all the rule ID conditions
                var condition = AzureTableHelper.AggregateCondition(TableOperators.Or, ruleConditions.Skip(i).Take(conditionBlockSize));
                // AND with the PK condition
                condition = TableQuery.CombineFilters(rulesPkCondition, TableOperators.And, condition);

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

            return CreateResponse(req, HttpStatusCode.OK, result);
        }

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
        public static async Task<HttpResponseMessage> GenerateReport([HttpTrigger(AuthorizationLevel.Anonymous, "post", Route = "report")]HttpRequestMessage req, TraceWriter log)
        {
            if (IsNotAuthenticated(req, log, out var res)) return res;

            log.Info("Generating a report");

            // 1) create a new report
            var reportId = AzureTableHelper.NewId;
            var reportTableResult = await AzureTableHelper.Insert(ReportTable.TableName, new ReportTable(NameIdentifier, reportId));

            var result = (ReportTable) reportTableResult.Result;

            // 2) run rules:
            //  a) load all the rules in memory
            var ruleRows = await AzureTableHelper.Query<RuleTable>(RuleTable.TableName,
                TableQuery.GenerateFilterCondition(AzureTableHelper.PartitionKey, QueryComparisons.Equal, NameIdentifier));

            var rules = ruleRows.Select(r => r.ToValue()).Select(TransactionRule.FromValue).ToList();

            //  b) query/stream all transactions
            // rule id, count
            var ruleCount = new Dictionary<string, int>();
            // transaction id, rule ids
            var transactionConflicts = new Dictionary<string, List<string>>();

            const int maxBatchSize = 100;
            var batch = new List<TransactionReportTable>();

            var transactionRows = AzureTableHelper.QueryStream<TransactionTable>(TransactionTable.TableName,
                TableQuery.GenerateFilterCondition(AzureTableHelper.PartitionKey, QueryComparisons.Equal, NameIdentifier));

            async Task ProcessTransaction(TransactionTable row)
            {
                var transaction = Transaction.FromValue(row.ToValue());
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
                batch.Add(TransactionReportTable.FromTransaction(NameIdentifier, reportId, transaction));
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
            var ruleReports = ruleCount.Select(rc => new RuleReportTable(NameIdentifier, reportId, rc.Key) { Count = rc.Value }).ToList();
            await AzureTableHelper.Insert(RuleReportTable.TableName, ruleReports);

            // save rule conflicts
            var ruleConflictReports = transactionConflicts.Select(tc =>
                new RuleConflictReportTable(NameIdentifier, reportId, tc.Key)
                {
                    MatchedRules = JsonUtil.ToJsonString(tc.Value)
                }).ToList();
            await AzureTableHelper.Insert(RuleConflictReportTable.TableName, ruleConflictReports);

            return CreateResponse(req, HttpStatusCode.OK, result.ToValue());
        }

        #endregion
    }
}
