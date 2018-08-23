using System;
using System.Linq;
using System.Net;
using System.Net.Http;
using FinanceLoader.Common;
using Microsoft.Azure.WebJobs.Host;

namespace FinanceLoader.Functions
{
    public static class FunctionsUtil
    {
        public static HttpResponseMessage CreateResponse(HttpRequestMessage request, HttpStatusCode code, object payload = null, string allowedMethods = null)
        {
            var allowedOrigin = Environment.GetEnvironmentVariable("Origin");
            var response = payload == null ? request.CreateResponse(code) : request.CreateResponse(code, payload);

            var origin = request.Headers.GetValues("Origin").FirstOrDefault();
            if (origin != null)
            {
                response.Headers.Add("Access-Control-Allow-Credentials", "true");
                response.Headers.Add("Access-Control-Allow-Origin", allowedOrigin);
                response.Headers.Add("Access-Control-Allow-Methods", allowedMethods ?? request.Method.Method);
                response.Headers.Add("Access-Control-Allow-Headers", "Authorization, Content-Type");
            }

            return response;
        }

        public static HttpResponseMessage CreateResponse(HttpRequestMessage request, int code, object payload = null, string allowedMethods = null)
        {
            return CreateResponse(request, (HttpStatusCode) code, payload, allowedMethods);
        }

        public static bool IsNotAuthenticated(HttpRequestMessage request, TraceWriter log, out HttpResponseMessage response)
        {
            if (!AuthenticationUtil.IsAuthenticated)
            {
                log.Warning($"Not authenticated for: {request.RequestUri}");
                response = request.CreateResponse(HttpStatusCode.Unauthorized);
                return true;
            }
            else
            {
                response = null;
                return false;
            }
        }
    }
}
