using System;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Threading.Tasks;
using FinanceLoader.Common;
using FinanceLoader.Common.Values;
using Microsoft.Azure.WebJobs;
using Microsoft.Azure.WebJobs.Extensions.Http;
using Microsoft.Azure.WebJobs.Host;
using Microsoft.WindowsAzure.Storage;

using static FinanceLoader.Functions.FunctionsUtil;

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

            var rule = await new RuleOperations(new TraceWriterLog(log)).ReadRule(id);

            return CreateResponse(req, HttpStatusCode.OK, rule);
        }

        [FunctionName("ReadRules")]
        public static async Task<HttpResponseMessage> ReadRules([HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = "rule")]HttpRequestMessage req,
            TraceWriter log)
        {
            if (IsNotAuthenticated(req, log, out var res)) return res;
            var category = req.GetQueryNameValuePairs().FirstOrDefault(q => string.Compare(q.Key, "category", StringComparison.OrdinalIgnoreCase) == 0).Value;

            log.Info($"Reading rules for category {category}");

            var rules = await new RuleOperations(new TraceWriterLog(log)).ReadRules(category);

            return CreateResponse(req, HttpStatusCode.OK, rules);
        }

        [FunctionName("CreateRule")]
        public static async Task<HttpResponseMessage> CreateRule([HttpTrigger(AuthorizationLevel.Anonymous, "post", Route = "rule")]HttpRequestMessage req, TraceWriter log)
        {
            if (IsNotAuthenticated(req, log, out var res)) return res;
            HttpResponseMessage result;
            var rule = await req.Content.ReadAsAsync<RuleValue>();
            try
            {
                var createdRule = await new RuleOperations(new TraceWriterLog(log)).CreateRule(rule);
                result = req.CreateResponse(HttpStatusCode.Created, createdRule);
            }
            catch (StorageException storageException)
            {
                result = req.CreateResponse(storageException.RequestInformation.HttpStatusCode);
                log.Error($"Could not create rule: {rule.RuleId}, {storageException.Message}", storageException);
            }
            catch (ArgumentException argumentException)
            {
                result = req.CreateErrorResponse(HttpStatusCode.BadRequest, argumentException.Message);
            }

            return result;
        }

        [FunctionName("UpdateRule")]
        public static async Task<HttpResponseMessage> UpdateRule([HttpTrigger(AuthorizationLevel.Anonymous, "put", Route = "rule/{id}")]HttpRequestMessage req, TraceWriter log, string id)
        {
            if (IsNotAuthenticated(req, log, out var res)) return res;

            HttpResponseMessage result;

            var rule = await req.Content.ReadAsAsync<RuleValue>();

            try
            {
                await new RuleOperations(new TraceWriterLog(log)).UpdateRule(rule);
                result = CreateResponse(req, HttpStatusCode.Accepted, rule);
            }
            catch (StorageException storageException)
            {
                result = req.CreateResponse(storageException.RequestInformation.HttpStatusCode);
                log.Error($"Could not update rule: {rule.RuleId}, {storageException.Message}",
                    storageException);
            }
            catch (ArgumentException argumentException)
            {
                result = req.CreateErrorResponse(HttpStatusCode.BadRequest, argumentException.Message);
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
                await new RuleOperations(new TraceWriterLog(log)).DeleteRule(id);
                result = CreateResponse(req, HttpStatusCode.Accepted);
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
