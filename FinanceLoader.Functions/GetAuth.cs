using System;
using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Logging;
using static FinanceLoader.Common.AuthenticationUtil;
using static FinanceLoader.Functions.FunctionsUtil;

namespace FinanceLoader.Functions
{
    public class GetAuth
    {
        private readonly ILogger<GetAuth> _logger;

        public GetAuth(ILogger<GetAuth> logger)
        {
            _logger = logger;
        }

        [Function("GetAuth")]
        public IActionResult Run([HttpTrigger(AuthorizationLevel.Anonymous, "get", "post")] HttpRequest req)
        {
            if (IsNotAuthenticated(req, _logger, out var res)) return res;

            _logger.LogInformation("Returning authentication information");
            _logger.LogInformation("Value of 'Production': {Production}", Environment.GetEnvironmentVariable("Production"));

            var currentPrincipal = CurrentPrincipal;

            if (!currentPrincipal.Identity.IsAuthenticated)
            {
                _logger.LogInformation("Principal is not authenticated");
                return CreateResponse(req, 200, "Not authenticated");
            }

            var content = "Nice to meet you: " + currentPrincipal.Identity.Name + " (also known as: " + currentPrincipal.FindFirst(ClaimTypes.NameIdentifier)?.Value + ")";
            return CreateResponse(req, 200, content);
        }
    }
}
