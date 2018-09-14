using System;
using System.Net;
using System.Net.Http;
using System.Security.Claims;
using Microsoft.Azure.WebJobs;
using Microsoft.Azure.WebJobs.Extensions.Http;
using Microsoft.Azure.WebJobs.Host;

using static FinanceLoader.Common.AuthenticationUtil;
using static FinanceLoader.Functions.FunctionsUtil;

namespace FinanceLoader.Functions
{
    public static class GetAuth
    {
        [FunctionName("GetAuth")]
        public static HttpResponseMessage Run([HttpTrigger(AuthorizationLevel.Anonymous, "get", "post", Route = null)]HttpRequestMessage req, TraceWriter log)
        {
            if (FunctionsUtil.IsNotAuthenticated(req, log, out var res)) return res;

            log.Info("Returning authentication information");
            log.Info("Value of 'Production': " + Environment.GetEnvironmentVariable("Production"));

            HttpResponseMessage result;

            var currentPrincipal = CurrentPrincipal;

            if (!currentPrincipal.Identity.IsAuthenticated)
            {
                log.Info("Principal is not authenticated");
                result = CreateResponse(req, HttpStatusCode.OK, "Not authenticated");
            }
            else
            {
                var content = "Nice to meet you: " + currentPrincipal.Identity.Name + " (also known as: " + currentPrincipal.FindFirst(ClaimTypes.NameIdentifier).Value + ")";

                result = CreateResponse(req, HttpStatusCode.OK, content);
            }

            return result;
        }
    }
}
