using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Threading.Tasks;
using FinanceLoader.Common;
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

        [FunctionName("GetReports")]
        public static async Task<HttpResponseMessage> GetReports([HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = "report")]HttpRequestMessage req, TraceWriter log)
        {
            if (IsNotAuthenticated(req, log, out var res)) return res;

            var reports = await new ReportOperations(new TraceWriterLog(log)).GetReports();

            return CreateResponse(req, HttpStatusCode.OK, reports);
        }

        [FunctionName("GetReport")]
        public static async Task<HttpResponseMessage> GetReport([HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = "report/{id}")]HttpRequestMessage req, TraceWriter log, string id)
        {
            if (IsNotAuthenticated(req, log, out var res)) return res;

            var report = await new ReportOperations(new TraceWriterLog(log)).GetTransactionReports(id);

            return CreateResponse(req, HttpStatusCode.OK, report);
        }

        [FunctionName("DownloadReport")]
        public static async Task<HttpResponseMessage> DownloadReport([HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = "report/{id}/csv")]HttpRequestMessage req, TraceWriter log, string id)
        {
            if (IsNotAuthenticated(req, log, out var res)) return res;

            var report = await new ReportOperations(new TraceWriterLog(log)).DownloadReport(id);
            var response = CreateResponse(req, HttpStatusCode.OK);
            response.Content = new StringContent(report);
            response.Content.Headers.ContentType = new MediaTypeHeaderValue("text/csv");

            return response;
        }

        [FunctionName("GetRuleConflictReport")]
        public static async Task<HttpResponseMessage> GetReportConflicts([HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = "report/{id}/conflict")]HttpRequestMessage req, TraceWriter log, string id)
        {
            if (IsNotAuthenticated(req, log, out var res)) return res;

            var report = await new ReportOperations(new TraceWriterLog(log)).GetConflictReport(id);

            return CreateResponse(req, HttpStatusCode.OK, report);
        }

        [FunctionName("GenerateReport")]
        public static async Task<HttpResponseMessage> GenerateReport([HttpTrigger(AuthorizationLevel.Anonymous, "post", Route = "report")]HttpRequestMessage req, TraceWriter log)
        {
            if (IsNotAuthenticated(req, log, out var res)) return res;

            var report = await new ReportOperations(new TraceWriterLog(log)).GenerateReport();

            return CreateResponse(req, HttpStatusCode.OK, report);
        }
    }
}
