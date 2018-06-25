using System;
using System.Security.Authentication;
using System.Security.Claims;
using System.Threading;

namespace FinanceLoader.Functions
{
    public static class AuthenticationUtil
    {
        /// <summary>
        /// Gets the current principal, also contains a fork for development mocking
        /// </summary>
        /// <returns>The claims principal from Thread.... or a fake one if not in production.</returns>
        public static ClaimsPrincipal GetCurrentPrincipal()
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

        /// <summary>
        /// Gets the name identifier from the current principal, used to identify the user.
        /// </summary>
        /// <returns>The value for <c>ClaimTypes.NameIdentifier</c></returns>
        public static string GetNameIdentifier()
        {
            if (!IsAuthenticated()) throw new AuthenticationException("Not authenticated");

            return GetCurrentPrincipal().FindFirst(ClaimTypes.NameIdentifier).Value;
        }

        /// <summary>
        /// Accesses <c>GetCurrentPrincipal()</c> to determine if the user is authenticated
        /// </summary>
        public static bool IsAuthenticated()
        {
            return GetCurrentPrincipal().Identity.IsAuthenticated;
        }
    }
}
