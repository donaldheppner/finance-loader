using System.Threading.Tasks;
using FinanceLoader.Common;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Logging;
using static FinanceLoader.Functions.FunctionsUtil;

namespace FinanceLoader.Functions
{
    public class ReportFunctions
    {
        private const string AllowedMethods = "GET, POST, OPTIONS";

        private readonly ILogger<ReportFunctions> _logger;

        public ReportFunctions(ILogger<ReportFunctions> logger)
        {
            _logger = logger;
        }

        [Function("ReportPreFlight")]
        public IActionResult PreFlight(
            [HttpTrigger(AuthorizationLevel.Anonymous, "options", Route = "report/{*any}")] HttpRequest req)
        {
            return CreateResponse(req, 200, allowedMethods: AllowedMethods);
        }

        [Function("GetReport")]
        public async Task<IActionResult> GetReport(
            [HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = "report")] HttpRequest req)
        {
            if (IsNotAuthenticated(req, _logger, out var res)) return res;

            var operations = new ReportOperations(new TraceWriterLog(_logger));

            var result = req.Query.TryGetValue("query", out var query)
                ? await operations.QueryReport(query.ToString())
                : await operations.GetReport();

            return CreateResponse(req, 200, result);
        }

        [Function("DownloadReport")]
        public async Task<IActionResult> DownloadReport(
            [HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = "report/csv")] HttpRequest req)
        {
            if (IsNotAuthenticated(req, _logger, out var res)) return res;

            var report = await new ReportOperations(new TraceWriterLog(_logger)).DownloadReport();

            ApplyCors(req, req.HttpContext.Response);
            return new ContentResult
            {
                Content = report,
                ContentType = "text/csv",
                StatusCode = 200
            };
        }

        [Function("GetRuleConflictReport")]
        public async Task<IActionResult> GetReportConflicts(
            [HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = "report/conflict")] HttpRequest req)
        {
            if (IsNotAuthenticated(req, _logger, out var res)) return res;

            var report = await new ReportOperations(new TraceWriterLog(_logger)).GetConflictReport();
            return CreateResponse(req, 200, report);
        }

        [Function("GenerateReport")]
        public async Task<IActionResult> GenerateReport(
            [HttpTrigger(AuthorizationLevel.Anonymous, "post", Route = "report")] HttpRequest req)
        {
            if (IsNotAuthenticated(req, _logger, out var res)) return res;

            await new ReportOperations(new TraceWriterLog(_logger)).GenerateReport();
            return CreateResponse(req, 200);
        }
    }
}
