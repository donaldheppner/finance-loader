using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Threading.Tasks;
using FinanceLoader.Functions.Tables;
using FinanceLoader.Functions.Values;
using Microsoft.Azure.WebJobs;
using Microsoft.Azure.WebJobs.Extensions.Http;
using Microsoft.Azure.WebJobs.Host;
using Microsoft.WindowsAzure.Storage.Table;

namespace FinanceLoader.Functions
{
    public static class ReportFunctions
    {
        [FunctionName("GetReports")]
        public static async Task<HttpResponseMessage> GetReports([HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = "report")]HttpRequestMessage req, TraceWriter log)
        {
            log.Info("Getting a list of available reports");

            var reports = await AzureTableHelper.Query<ReportTable>(ReportTable.TableName,
                TableQuery.GenerateFilterCondition(AzureTableHelper.PartitionKey, QueryComparisons.Equal, AuthenticationUtil.NameIdentifier));

            return req.CreateResponse(HttpStatusCode.OK, reports.Select(r => r.ToValue()));
        }

        [FunctionName("GetReport")]
        public static async Task<HttpResponseMessage> GetReport([HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = "report/{id}")]HttpRequestMessage req, TraceWriter log, string id)
        {
            log.Info("Getting a report");

            return req.CreateResponse(HttpStatusCode.OK, await GetReportValue(id));
        }

        private static async Task<IEnumerable<TransactionReportValue>> GetReportValue(string id)
        {
            var reportTransactions = await AzureTableHelper.Query<TransactionReportTable>(TransactionReportTable.TableName,
                TableQuery.GenerateFilterCondition(AzureTableHelper.PartitionKey, QueryComparisons.Equal, AbstractReportTable.GetPartitionKey(AuthenticationUtil.NameIdentifier, id)));

            return reportTransactions.Select(r => r.ToValue());
        }

        [FunctionName("GetRuleConflictReport")]
        public static async Task<HttpResponseMessage> GetReportConflicts([HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = "report/{id}/conflict")]HttpRequestMessage req, TraceWriter log, string id)
        {
            log.Info("Getting the rules that conflicted for a given report");

            var conflicts = await AzureTableHelper.Query<RuleConflictReportTable>(RuleConflictReportTable.TableName,
                TableQuery.GenerateFilterCondition(AzureTableHelper.PartitionKey, QueryComparisons.Equal, AbstractReportTable.GetPartitionKey(AuthenticationUtil.NameIdentifier, id)));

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
                TableQuery.GenerateFilterCondition(AzureTableHelper.PartitionKey, QueryComparisons.Equal, AuthenticationUtil.NameIdentifier);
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
                TableQuery.GenerateFilterCondition(AzureTableHelper.PartitionKey, QueryComparisons.Equal, AuthenticationUtil.NameIdentifier);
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
            RuleConflictReportValue result = new RuleConflictReportValue
            {
                Conflicts = conflicts.Select(c => new RuleConflictValue
                {
                    Transaction = transactions[c.TransactionId],
                    RuleIds = JsonUtil.FromJsonString<string[]>(c.MatchedRules)
                }).ToArray(),
                Rules = rules.ToArray()
            };

            return req.CreateResponse(HttpStatusCode.OK, result);
        }
    }
}
