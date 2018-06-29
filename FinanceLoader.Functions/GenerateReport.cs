using System.Collections.Async;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Threading.Tasks;
using FinanceLoader.Functions.Rules;
using FinanceLoader.Functions.Tables;
using FinanceLoader.Functions.Values;
using Microsoft.Azure.WebJobs;
using Microsoft.Azure.WebJobs.Extensions.Http;
using Microsoft.Azure.WebJobs.Host;
using Microsoft.WindowsAzure.Storage.Table;

namespace FinanceLoader.Functions
{
    public static class GenerateReport
    {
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
        public static async Task<HttpResponseMessage> Run([HttpTrigger(AuthorizationLevel.Anonymous, "get", "post", Route = null)]HttpRequestMessage req, TraceWriter log)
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
                batch.Add(GetTable(AuthenticationUtil.NameIdentifier, reportId, transaction));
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
                    MatchedRules = string.Join(",", tc)
                }).ToList();
            await AzureTableHelper.Insert(RuleConflictReportTable.TableName, ruleConflictReports);

            return req.CreateResponse(HttpStatusCode.OK);
        }

        private static TransactionReportTable GetTable(string userId, string reportId, Transaction transaction)
        {
            return new TransactionReportTable(userId, reportId, transaction.TransactionId)
            {
                TransactionDate = transaction.TransactionDate,
                Description = transaction.Description,
                Credit = transaction.Credit,
                Debit = transaction.Debit,
                Balance = transaction.Balance,
                Source = transaction.Source,
                Category = transaction.Category,
                CategoryOverride = transaction.CategoryOverride,
                Tags = JsonUtil.ToJsonString(transaction.Tags),
                TagsOverride = JsonUtil.ToJsonString(transaction.TagsOverride),
                MatchedRuleId = transaction.MatchedRule?.Id
            };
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
    }
}
