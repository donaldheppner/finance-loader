using System;
using System.Security.Authentication;
using System.Security.Claims;
using System.Threading;

namespace FinanceLoader.Common
{
    public static class AuthenticationUtil
    {
        // AsyncLocal flows correctly through async/await; Thread.CurrentPrincipal does not.
        private static readonly AsyncLocal<ClaimsPrincipal> CurrentValue = new AsyncLocal<ClaimsPrincipal>();

        /// <summary>
        /// Sets the principal for the current async flow. Call <see cref="ClearPrincipal"/> when the request ends.
        /// Typically called by a Functions worker middleware after parsing the EasyAuth client-principal header.
        /// </summary>
        public static void SetPrincipal(ClaimsPrincipal principal)
        {
            CurrentValue.Value = principal;
        }

        public static void ClearPrincipal()
        {
            CurrentValue.Value = null;
        }

        /// <summary>
        /// Gets the current principal. Returns the value set by <see cref="SetPrincipal"/> if any;
        /// otherwise a mock developer principal when <c>Production=false</c>;
        /// otherwise an unauthenticated anonymous principal.
        /// </summary>
        public static ClaimsPrincipal CurrentPrincipal
        {
            get
            {
                var current = CurrentValue.Value;
                if (current != null)
                {
                    return current;
                }

                if (Environment.GetEnvironmentVariable("Production") == "false")
                {
                    return new ClaimsPrincipal(new ClaimsIdentity(new[]
                    {
                        new Claim(ClaimTypes.Name, "developer@developer.com"),
                        new Claim(ClaimTypes.NameIdentifier, "developmentClaimName")
                    }, "mock"));
                }

                return new ClaimsPrincipal(new ClaimsIdentity());
            }
        }

        /// <summary>
        /// The <see cref="ClaimTypes.NameIdentifier"/> claim, used as the user partition key.
        /// </summary>
        public static string NameIdentifier
        {
            get
            {
                if (!IsAuthenticated) throw new AuthenticationException("Not authenticated");
                return CurrentPrincipal.FindFirst(ClaimTypes.NameIdentifier)?.Value
                    ?? throw new AuthenticationException("Authenticated principal has no NameIdentifier claim");
            }
        }

        public static bool IsAuthenticated => CurrentPrincipal.Identity?.IsAuthenticated == true;
    }
}
