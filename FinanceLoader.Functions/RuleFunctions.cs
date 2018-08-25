using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Threading.Tasks;
using FinanceLoader.Common;
using FinanceLoader.Common.Tables;
using FinanceLoader.Common.Values;
using Microsoft.Azure.WebJobs;
using Microsoft.Azure.WebJobs.Extensions.Http;
using Microsoft.Azure.WebJobs.Host;
using Microsoft.WindowsAzure.Storage;
using Microsoft.WindowsAzure.Storage.Table;

using static FinanceLoader.Functions.FunctionsUtil;
using static FinanceLoader.Common.AuthenticationUtil;

namespace FinanceLoader.Functions
{
    public static class RuleFunctions
    {
        private const string AllowedMethods = "GET, PUT, POST, DELETE, OPTIONS";

        [FunctionName("RulesPreFlight")]
        public static HttpResponseMessage PreFlight(
            [HttpTrigger(AuthorizationLevel.Anonymous, "options", Route = "rule/{*any}")] HttpRequestMessage req,
            TraceWriter log)
        {
            return CreateResponse(req, HttpStatusCode.OK, allowedMethods: AllowedMethods);
        }

        #region Helper Methods

        // creates a response message containing validation errors, if any
        internal static bool IsValid(HttpRequestMessage req, RuleValue rule, out string errorMessage)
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

        private static string GetRuleUri(HttpRequestMessage req, RuleValue rule)
        {
            return new Uri(req.RequestUri, rule.RuleId).AbsoluteUri;
        }

        #endregion

        [FunctionName("ReadRule")]
        public static async Task<HttpResponseMessage> ReadRule([HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = "rule/{id}")]HttpRequestMessage req,
            TraceWriter log, string id)
        {
            if (IsNotAuthenticated(req, log, out var res)) return res;

            log.Info($"Reading rule with id: {id}");

            var result = await AzureTableHelper.Get<RuleTable>(RuleTable.TableName, NameIdentifier, id);

            return CreateResponse(req, HttpStatusCode.OK, result.ToValue());
        }

        [FunctionName("ReadRules")]
        public static async Task<HttpResponseMessage> ReadRules([HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = "rule")]HttpRequestMessage req,
            TraceWriter log)
        {
            if (IsNotAuthenticated(req, log, out var res)) return res;

            log.Info("Reading rules");

            var category = req.GetQueryNameValuePairs().FirstOrDefault(q => string.Compare(q.Key, "category", StringComparison.OrdinalIgnoreCase) == 0).Value;
            List<string> conditions = new List<string>
            {
                TableQuery.GenerateFilterCondition(AzureTableHelper.PartitionKey, QueryComparisons.Equal, NameIdentifier)
            };

            if (!string.IsNullOrEmpty(category))
            {
                conditions.Add(TableQuery.GenerateFilterCondition(nameof(RuleTable.Category), QueryComparisons.Equal, category));
            }

            var result = await AzureTableHelper.Query<RuleTable>(RuleTable.TableName, conditions);
            return CreateResponse(req, HttpStatusCode.OK, result.Select(r => r.ToValue()));
        }

        [FunctionName("CreateRule")]
        public static async Task<HttpResponseMessage> CreateRule([HttpTrigger(AuthorizationLevel.Anonymous, "post", Route = "rule")]HttpRequestMessage req, TraceWriter log)
        {
            if (IsNotAuthenticated(req, log, out var res)) return res;

            log.Info("Creating a rule");
            HttpResponseMessage result;

            var rule = await req.Content.ReadAsAsync<RuleValue>();
            if (IsValid(req, rule, out var errorMessage))
            {
                // provide a guid if one wasn't provided
                if (string.IsNullOrEmpty(rule.RuleId))
                {
                    rule.RuleId = Guid.NewGuid().ToString("N");
                }

                log.Info($"Creating rule: {rule.RuleId} for category: {rule.Category}");
                try
                {
                    var tableResult = await AzureTableHelper.Insert(RuleTable.TableName,
                        RuleTable.FromValue(NameIdentifier, rule));

                    log.Info($"Created rule: {rule.RuleId} with status code: {tableResult.HttpStatusCode}");

                    result = CreateResponse(req, HttpStatusCode.Created, rule);
                }
                catch (StorageException storageException)
                {
                    result = req.CreateResponse(storageException.RequestInformation.HttpStatusCode);
                    log.Error($"Could not create rule: {rule.RuleId}, {storageException.Message}", storageException);
                }
            }
            else
            {
                result = req.CreateErrorResponse(HttpStatusCode.BadRequest, errorMessage);
            }

            return result;
        }

        [FunctionName("UpdateRule")]
        public static async Task<HttpResponseMessage> UpdateRule([HttpTrigger(AuthorizationLevel.Anonymous, "put", Route = "rule/{id}")]HttpRequestMessage req, TraceWriter log, string id)
        {
            if (IsNotAuthenticated(req, log, out var res)) return res;

            HttpResponseMessage result;
            log.Info("Updating a rule");

            var rule = await req.Content.ReadAsAsync<RuleValue>();

            if (IsValid(req, rule, out var errorMessage))
            {
                // provide a guid if one wasn't provided
                if (string.IsNullOrEmpty(rule.RuleId))
                {
                    result = req.CreateErrorResponse(HttpStatusCode.BadRequest, "rule id required");
                }
                else
                {
                    log.Info($"Updating rule: {rule.RuleId}");
                    try
                    {
                        var ruleTable = RuleTable.FromValue(NameIdentifier, rule);
                        ruleTable.ETag = "*";
                        var tableResult = await AzureTableHelper.Replace(RuleTable.TableName, ruleTable);

                        log.Info($"Updated rule: {rule.RuleId} with status code: {tableResult.HttpStatusCode}");

                        result = CreateResponse(req, HttpStatusCode.Accepted, rule);
                    }
                    catch (StorageException storageException)
                    {
                        result = req.CreateResponse(storageException.RequestInformation.HttpStatusCode);
                        log.Error($"Could not update rule: {rule.RuleId}, {storageException.Message}",
                            storageException);
                    }
                }
            }
            else
            {
                result = req.CreateErrorResponse(HttpStatusCode.BadRequest, errorMessage);
            }

            return result;
        }

        [FunctionName("DeleteRule")]
        public static async Task<HttpResponseMessage> DeleteRule([HttpTrigger(AuthorizationLevel.Anonymous, "delete", Route = "rule/{id}")]HttpRequestMessage req, TraceWriter log, string id)
        {
            if (IsNotAuthenticated(req, log, out var res)) return res;

            log.Info("Deleting a rule");
            HttpResponseMessage result;

            try
            {
                var tableResult = await AzureTableHelper.Delete(RuleTable.TableName, new RuleTable(NameIdentifier, id) { ETag = "*" });
                log.Info("Deleted rule: " + id);

                result = CreateResponse(req, tableResult.HttpStatusCode);
            }
            catch (StorageException storageException)
            {
                log.Error("Could not delete rule: " + id + ", " + storageException.Message, storageException);

                result = req.CreateResponse(storageException.RequestInformation.HttpStatusCode);
            }

            return result;
        }
    }
}
