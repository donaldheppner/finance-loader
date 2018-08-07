using System;
using System.Net;
using System.Net.Http;
using System.Security.Authentication;
using System.Security.Claims;
using System.Threading;
using Microsoft.Azure.WebJobs.Host;

namespace FinanceLoader.Functions
{
    public static class AuthenticationUtil
    {
        /// <summary>
        /// Gets the current principal, also contains a fork for development mocking
        /// </summary>
        /// <value>The claims principal from Thread.... or a fake one if not in production.</value>
        public static ClaimsPrincipal CurrentPrincipal
        {
            get
            {
                ClaimsPrincipal result;

                if (Environment.GetEnvironmentVariable("Production") == "false")
                {
                    result = new ClaimsPrincipal(new ClaimsIdentity(new[]
                    {
                        new Claim(ClaimTypes.Name, "developer@developer.com"),
                        new Claim(ClaimTypes.NameIdentifier, "developmentClaimName")
                    }, "mock"));
                }
                else
                {
                    result = (ClaimsPrincipal) Thread.CurrentPrincipal;
                }

                return result;
            }
        }

        /// <summary>
        /// Gets the name identifier from the current principal, used to identify the user.
        /// </summary>
        /// <value>The value for <c>ClaimTypes.NameIdentifier</c>
        /// </value>
        public static string NameIdentifier
        {
            get
            {
                if (!IsAuthenticated) throw new AuthenticationException("Not authenticated");

                return CurrentPrincipal.FindFirst(ClaimTypes.NameIdentifier).Value;
            }
        }

        /// <summary>
        /// Accesses <c>GetCurrentPrincipal()</c> to determine if the user is authenticated
        /// </summary>
        public static bool IsAuthenticated => CurrentPrincipal.Identity.IsAuthenticated;

        public static bool IsNotAuthenticated(HttpRequestMessage request, TraceWriter log, out HttpResponseMessage response)
        {
            if (!IsAuthenticated)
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
