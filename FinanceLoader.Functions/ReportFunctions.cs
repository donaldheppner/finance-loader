using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Threading.Tasks;
using FinanceLoader.Common;
using FinanceLoader.Common.Values;
using Microsoft.Azure.WebJobs;
using Microsoft.Azure.WebJobs.Extensions.Http;
using Microsoft.Azure.WebJobs.Host;
using static FinanceLoader.Functions.FunctionsUtil;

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

        [FunctionName("GetReport")]
        public static async Task<HttpResponseMessage> GetReport([HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = "report")]HttpRequestMessage req, TraceWriter log)
        {
            if (IsNotAuthenticated(req, log, out var res))
            {
                return res;
            }

            IEnumerable<TransactionReportValue> result;
            var operations = new ReportOperations(new TraceWriterLog(log));

            var queryParameters = req.GetQueryNameValuePairs().ToDictionary(q => q.Key, q => q.Value);
            if (queryParameters.TryGetValue("query", out var query))
            {
                result = await operations.QueryReport(query);
            }
            else
            {
                result = await operations.GetReport();
            }

            return CreateResponse(req, HttpStatusCode.OK, result);
        }

        [FunctionName("DownloadReport")]
        public static async Task<HttpResponseMessage> DownloadReport([HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = "report/csv")]HttpRequestMessage req, TraceWriter log)
        {
            if (IsNotAuthenticated(req, log, out var res)) return res;

            var report = await new ReportOperations(new TraceWriterLog(log)).DownloadReport();
            var response = CreateResponse(req, HttpStatusCode.OK);
            response.Content = new StringContent(report);
            response.Content.Headers.ContentType = new MediaTypeHeaderValue("text/csv");

            return response;
        }

        [FunctionName("GetRuleConflictReport")]
        public static async Task<HttpResponseMessage> GetReportConflicts([HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = "report/conflict")]HttpRequestMessage req, TraceWriter log)
        {
            if (IsNotAuthenticated(req, log, out var res)) return res;

            var report = await new ReportOperations(new TraceWriterLog(log)).GetConflictReport();

            return CreateResponse(req, HttpStatusCode.OK, report);
        }

        [FunctionName("GenerateReport")]
        public static async Task<HttpResponseMessage> GenerateReport([HttpTrigger(AuthorizationLevel.Anonymous, "post", Route = "report")]HttpRequestMessage req, TraceWriter log)
        {
            if (IsNotAuthenticated(req, log, out var res)) return res;

            await new ReportOperations(new TraceWriterLog(log)).GenerateReport();

            return CreateResponse(req, HttpStatusCode.OK);
        }
    }
}
