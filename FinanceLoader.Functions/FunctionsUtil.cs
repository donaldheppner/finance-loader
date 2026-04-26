using System;
using System.IO;
using System.Threading.Tasks;
using FinanceLoader.Common;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;

namespace FinanceLoader.Functions
{
    public static class FunctionsUtil
    {
        /// <summary>
        /// Adds CORS headers to the response based on the request's Origin header.
        /// </summary>
        public static void ApplyCors(HttpRequest request, HttpResponse response, string allowedMethods = null)
        {
            var allowedOrigin = Environment.GetEnvironmentVariable("Origin");
            if (!request.Headers.ContainsKey("Origin")) return;

            response.Headers["Access-Control-Allow-Credentials"] = "true";
            response.Headers["Access-Control-Allow-Origin"] = allowedOrigin;
            response.Headers["Access-Control-Allow-Methods"] = allowedMethods ?? request.Method;
            response.Headers["Access-Control-Allow-Headers"] = "Authorization, Content-Type";
        }

        public static IActionResult CreateResponse(HttpRequest request, int statusCode, object payload = null, string allowedMethods = null)
        {
            ApplyCors(request, request.HttpContext.Response, allowedMethods);

            if (payload == null)
            {
                return new StatusCodeResult(statusCode);
            }

            if (payload is string s)
            {
                return new ContentResult { Content = s, StatusCode = statusCode };
            }

            return new ObjectResult(payload) { StatusCode = statusCode };
        }

        /// <summary>
        /// TODO: production auth needs to read EasyAuth headers (X-MS-CLIENT-PRINCIPAL) and set Thread.CurrentPrincipal.
        /// In dev mode (Production=false), <see cref="AuthenticationUtil"/> returns a mock principal so this works as-is.
        /// </summary>
        public static bool IsNotAuthenticated(HttpRequest request, ILogger log, out IActionResult response)
        {
            if (!AuthenticationUtil.IsAuthenticated)
            {
                log.LogWarning("Not authenticated for: {Path}", request.Path);
                response = CreateResponse(request, 401);
                return true;
            }

            response = null;
            return false;
        }

        public static async Task<T> ReadJsonAsync<T>(HttpRequest request) where T : class
        {
            using (var reader = new StreamReader(request.Body))
            {
                var body = await reader.ReadToEndAsync();
                return JsonUtil.FromJsonString<T>(body);
            }
        }
    }
}
