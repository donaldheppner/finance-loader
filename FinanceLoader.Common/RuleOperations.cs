using FinanceLoader.Common.Tables;
using FinanceLoader.Common.Values;
using Microsoft.WindowsAzure.Storage.Table;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using static FinanceLoader.Common.AuthenticationUtil;

namespace FinanceLoader.Common
{
    public class RuleOperations
    {
        private readonly ILog _log;

        public RuleOperations(ILog log)
        {
            _log = log;
        }

        // creates a response message containing validation errors, if any
        public static bool IsValid(RuleValue rule, out string errorMessage)
        {
            // rule validation
            if (string.IsNullOrEmpty(rule.Category))
            {
                errorMessage = "Rule category is required";
            }
            else if (string.IsNullOrEmpty(rule.Description) && string.IsNullOrEmpty(rule.Source) &&
                     rule.Credit == null &&
                     rule.Debit == null && rule.Balance == null)
            {
                errorMessage = "Rule must have at least one condition";
            }
            else if (rule.Precedence < 1)
            {
                errorMessage = "Rule must have a precedence greater than 0";
            }
            else
            {
                errorMessage = null;
            }

            return errorMessage == null;
        }

        public async Task<RuleValue> ReadRule(string id)
        {
            _log.Info($"Reading rule with id: {id}");

            var result = await AzureTableHelper.Get<RuleTable>(RuleTable.TableName, NameIdentifier, id);
            return result.ToValue();
        }

        public async Task<IEnumerable<RuleValue>> ReadRules(string category)
        {
            _log.Info("Reading rules");

            var conditions = new List<string>
            {
                TableQuery.GenerateFilterCondition(AzureTableHelper.PartitionKey, QueryComparisons.Equal, NameIdentifier)
            };

            if (!string.IsNullOrEmpty(category))
            {
                conditions.Add(TableQuery.GenerateFilterCondition(nameof(RuleTable.Category), QueryComparisons.Equal, category));
            }

            var result = await AzureTableHelper.Query<RuleTable>(RuleTable.TableName, conditions);
            return result.Select(r => r.ToValue());
        }

        public async Task<RuleValue> CreateRule(RuleValue rule)
        {
            if (!IsValid(rule, out var errorMessage))
            {
                throw new ArgumentException(errorMessage);
            }

            // provide a guid if one wasn't provided
            if (string.IsNullOrEmpty(rule.RuleId))
            {
                rule.RuleId = Guid.NewGuid().ToString("N");
            }

            _log.Info($"Creating rule: {rule.RuleId} for category: {rule.Category}");

            var tableResult = await AzureTableHelper.Insert(RuleTable.TableName,
                RuleTable.FromValue(NameIdentifier, rule));

            _log.Info($"Created rule: {rule.RuleId} with status code: {tableResult.HttpStatusCode}");

            return rule;
        }

        public async Task UpdateRule(RuleValue rule)
        {
            _log.Info("Updating a rule");

            if (!IsValid(rule, out var errorMessage))
            {
                throw new ArgumentException(errorMessage);
            }

            // provide a guid if one wasn't provided
            if (string.IsNullOrEmpty(rule.RuleId))
            {
                throw new ArgumentException("rule id required");
            }

            _log.Info($"Updating rule: {rule.RuleId}");
            var ruleTable = RuleTable.FromValue(NameIdentifier, rule);
            ruleTable.ETag = "*";
            var tableResult = await AzureTableHelper.Replace(RuleTable.TableName, ruleTable);

            _log.Info($"Updated rule: {rule.RuleId} with status code: {tableResult.HttpStatusCode}");
        }

        public async Task DeleteRule(string id)
        {
            _log.Info("Deleting a rule");

            await AzureTableHelper.Delete(RuleTable.TableName, new RuleTable(NameIdentifier, id) { ETag = "*" });

            _log.Info("Deleted rule: " + id);
        }
    }
}
