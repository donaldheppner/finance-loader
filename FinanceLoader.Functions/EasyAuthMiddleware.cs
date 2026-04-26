using System;
using System.Linq;
using System.Security.Claims;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using FinanceLoader.Common;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Middleware;
using Microsoft.Extensions.Logging;

namespace FinanceLoader.Functions
{
    /// <summary>
    /// Reads the <c>X-MS-CLIENT-PRINCIPAL</c> header populated by App Service Authentication (EasyAuth)
    /// and sets the resulting <see cref="ClaimsPrincipal"/> on <see cref="AuthenticationUtil"/> for the
    /// duration of the function invocation.
    /// </summary>
    public class EasyAuthMiddleware : IFunctionsWorkerMiddleware
    {
        private const string ClientPrincipalHeader = "X-MS-CLIENT-PRINCIPAL";

        public async Task Invoke(FunctionContext context, FunctionExecutionDelegate next)
        {
            var httpContext = context.GetHttpContext();
            if (httpContext != null &&
                httpContext.Request.Headers.TryGetValue(ClientPrincipalHeader, out var headerValues))
            {
                var principal = TryParse(headerValues.ToString());
                if (principal != null)
                {
                    AuthenticationUtil.SetPrincipal(principal);
                }
                else
                {
                    var logger = context.GetLogger<EasyAuthMiddleware>();
                    logger.LogWarning("Failed to parse {Header}; treating request as anonymous.", ClientPrincipalHeader);
                }
            }

            try
            {
                await next(context);
            }
            finally
            {
                AuthenticationUtil.ClearPrincipal();
            }
        }

        /// <summary>
        /// Parses the base64-encoded JSON envelope EasyAuth places in <c>X-MS-CLIENT-PRINCIPAL</c>:
        /// <code>{"auth_typ":"aad","name_typ":"...","role_typ":"...","claims":[{"typ":"...","val":"..."}]}</code>
        /// </summary>
        private static ClaimsPrincipal TryParse(string headerValue)
        {
            try
            {
                var json = Encoding.UTF8.GetString(Convert.FromBase64String(headerValue));
                using var doc = JsonDocument.Parse(json);
                var root = doc.RootElement;

                var authType = root.TryGetProperty("auth_typ", out var t) ? t.GetString() : null;
                if (string.IsNullOrEmpty(authType))
                {
                    return null;
                }

                var nameType = root.TryGetProperty("name_typ", out var n) ? n.GetString() : ClaimTypes.Name;
                var roleType = root.TryGetProperty("role_typ", out var r) ? r.GetString() : ClaimTypes.Role;

                if (!root.TryGetProperty("claims", out var claimsElement) || claimsElement.ValueKind != JsonValueKind.Array)
                {
                    return null;
                }

                var claims = claimsElement
                    .EnumerateArray()
                    .Where(c => c.TryGetProperty("typ", out _) && c.TryGetProperty("val", out _))
                    .Select(c => new Claim(
                        c.GetProperty("typ").GetString() ?? string.Empty,
                        c.GetProperty("val").GetString() ?? string.Empty))
                    .ToList();

                if (claims.Count == 0)
                {
                    return null;
                }

                var identity = new ClaimsIdentity(claims, authType, nameType, roleType);
                return new ClaimsPrincipal(identity);
            }
            catch (FormatException)
            {
                return null;
            }
            catch (JsonException)
            {
                return null;
            }
        }
    }
}
