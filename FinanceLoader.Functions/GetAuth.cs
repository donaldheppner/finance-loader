using System;
using System.Net;
using System.Net.Http;
using System.Security.Claims;
using Microsoft.Azure.WebJobs;
using Microsoft.Azure.WebJobs.Extensions.Http;
using Microsoft.Azure.WebJobs.Host;

namespace FinanceLoader.Functions
{
    public static class GetAuth
    {
        [FunctionName("GetAuth")]
        public static HttpResponseMessage Run([HttpTrigger(AuthorizationLevel.Anonymous, "get", "post", Route = null)]HttpRequestMessage req, TraceWriter log)
        {
            log.Info("Returning authentication information");
            log.Info("Value of 'Production': " + Environment.GetEnvironmentVariable("Production"));

            HttpResponseMessage result;

            var currentPrincipal = AuthenticationUtil.GetCurrentPrincipal();

            if (!currentPrincipal.Identity.IsAuthenticated)
            {
                log.Info("Principal is not authenticated");
                result = req.CreateResponse(HttpStatusCode.OK, "Not authenticated");
            }
            else
            {
                var content = "Nice to meet you: " + currentPrincipal.Identity.Name + " (also known as: " + currentPrincipal.FindFirst(ClaimTypes.NameIdentifier).Value + ")";

                result = req.CreateResponse(HttpStatusCode.OK, content);
            }

            return result;
        }
    }
}
