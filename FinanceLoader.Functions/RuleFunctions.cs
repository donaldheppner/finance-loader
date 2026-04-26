using System;
using System.Threading.Tasks;
using Azure;
using FinanceLoader.Common;
using FinanceLoader.Common.Values;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Logging;
using static FinanceLoader.Functions.FunctionsUtil;

namespace FinanceLoader.Functions
{
    public class RuleFunctions
    {
        private const string AllowedMethods = "GET, PUT, POST, DELETE, OPTIONS";

        private readonly ILogger<RuleFunctions> _logger;

        public RuleFunctions(ILogger<RuleFunctions> logger)
        {
            _logger = logger;
        }

        [Function("RulesPreFlight")]
        public IActionResult PreFlight(
            [HttpTrigger(AuthorizationLevel.Anonymous, "options", Route = "rule/{*any}")] HttpRequest req)
        {
            return CreateResponse(req, 200, allowedMethods: AllowedMethods);
        }

        [Function("ReadRule")]
        public async Task<IActionResult> ReadRule(
            [HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = "rule/{id}")] HttpRequest req,
            string id)
        {
            if (IsNotAuthenticated(req, _logger, out var res)) return res;

            var rule = await new RuleOperations(new TraceWriterLog(_logger)).ReadRule(id);
            return CreateResponse(req, 200, rule);
        }

        [Function("ReadRules")]
        public async Task<IActionResult> ReadRules(
            [HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = "rule")] HttpRequest req)
        {
            if (IsNotAuthenticated(req, _logger, out var res)) return res;

            var category = req.Query.TryGetValue("category", out var values) ? values.ToString() : null;
            _logger.LogInformation("Reading rules for category {Category}", category);

            var rules = await new RuleOperations(new TraceWriterLog(_logger)).ReadRules(category);
            return CreateResponse(req, 200, rules);
        }

        [Function("CreateRule")]
        public async Task<IActionResult> CreateRule(
            [HttpTrigger(AuthorizationLevel.Anonymous, "post", Route = "rule")] HttpRequest req)
        {
            if (IsNotAuthenticated(req, _logger, out var res)) return res;

            var rule = await ReadJsonAsync<RuleValue>(req);
            try
            {
                var createdRule = await new RuleOperations(new TraceWriterLog(_logger)).CreateRule(rule);
                return CreateResponse(req, 201, createdRule);
            }
            catch (RequestFailedException requestFailed)
            {
                _logger.LogError(requestFailed, "Could not create rule: {RuleId}", rule?.RuleId);
                return CreateResponse(req, requestFailed.Status);
            }
            catch (ArgumentException argumentException)
            {
                return CreateResponse(req, 400, argumentException.Message);
            }
        }

        [Function("UpdateRule")]
        public async Task<IActionResult> UpdateRule(
            [HttpTrigger(AuthorizationLevel.Anonymous, "put", Route = "rule/{id}")] HttpRequest req,
            string id)
        {
            if (IsNotAuthenticated(req, _logger, out var res)) return res;

            var rule = await ReadJsonAsync<RuleValue>(req);
            try
            {
                await new RuleOperations(new TraceWriterLog(_logger)).UpdateRule(rule);
                return CreateResponse(req, 202, rule);
            }
            catch (RequestFailedException requestFailed)
            {
                _logger.LogError(requestFailed, "Could not update rule: {RuleId}", rule?.RuleId);
                return CreateResponse(req, requestFailed.Status);
            }
            catch (ArgumentException argumentException)
            {
                return CreateResponse(req, 400, argumentException.Message);
            }
        }

        [Function("DeleteRule")]
        public async Task<IActionResult> DeleteRule(
            [HttpTrigger(AuthorizationLevel.Anonymous, "delete", Route = "rule/{id}")] HttpRequest req,
            string id)
        {
            if (IsNotAuthenticated(req, _logger, out var res)) return res;

            _logger.LogInformation("Deleting a rule");
            try
            {
                await new RuleOperations(new TraceWriterLog(_logger)).DeleteRule(id);
                return CreateResponse(req, 202);
            }
            catch (RequestFailedException requestFailed)
            {
                _logger.LogError(requestFailed, "Could not delete rule: {RuleId}", id);
                return CreateResponse(req, requestFailed.Status);
            }
        }
    }
}
