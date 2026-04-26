using System.Linq;
using System.Threading.Tasks;
using Azure;
using FinanceLoader.Common;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Logging;
using static FinanceLoader.Functions.FunctionsUtil;

namespace FinanceLoader.Functions
{
    public class CategoryFunctions
    {
        private const string AllowedMethods = "GET, PUT, POST, DELETE, OPTIONS";

        private readonly ILogger<CategoryFunctions> _logger;

        public CategoryFunctions(ILogger<CategoryFunctions> logger)
        {
            _logger = logger;
        }

        public class CategoryName
        {
            public string Name { get; set; }
        }

        [Function("CategoriesPreFlight")]
        public IActionResult PreFlight(
            [HttpTrigger(AuthorizationLevel.Anonymous, "options", Route = "category/{*any}")] HttpRequest req)
        {
            return CreateResponse(req, 200, allowedMethods: AllowedMethods);
        }

        [Function("UpdateCategory")]
        public async Task<IActionResult> UpdateCategory(
            [HttpTrigger(AuthorizationLevel.Anonymous, "put", Route = "category/{name}")] HttpRequest req,
            string name)
        {
            if (IsNotAuthenticated(req, _logger, out var res)) return res;

            var categoryName = await ReadJsonAsync<CategoryName>(req);
            var newCategory = categoryName?.Name;
            if (string.IsNullOrEmpty(newCategory))
            {
                return CreateResponse(req, 400, "new category name required");
            }

            try
            {
                await new CategoryOperations(new TraceWriterLog(_logger)).UpdateCategory(name, newCategory);
                return CreateResponse(req, 202);
            }
            catch (RequestFailedException requestFailed)
            {
                return CreateResponse(req, requestFailed.Status, requestFailed.Message);
            }
        }

        [Function("CreateCategory")]
        public async Task<IActionResult> CreateCategory(
            [HttpTrigger(AuthorizationLevel.Anonymous, "post", Route = "category")] HttpRequest req)
        {
            if (IsNotAuthenticated(req, _logger, out var res)) return res;

            if (req.HasFormContentType)
            {
                return await ImportCategoriesAndRules(req);
            }

            var categoryName = await ReadJsonAsync<CategoryName>(req);

            try
            {
                await new CategoryOperations(new TraceWriterLog(_logger)).CreateCategory(categoryName.Name);
                return CreateResponse(req, 201, $"{req.Scheme}://{req.Host}{req.Path}/{categoryName.Name}");
            }
            catch (RequestFailedException requestFailed)
            {
                _logger.LogError(requestFailed, "Could not create category: {Category}", categoryName?.Name);
                return CreateResponse(req, requestFailed.Status);
            }
        }

        /// <summary>
        /// Handles import requests when JSON files are posted to the categories endpoint
        /// </summary>
        private async Task<IActionResult> ImportCategoriesAndRules(HttpRequest req)
        {
            _logger.LogInformation("Importing categories and rules");

            var form = await req.ReadFormAsync();
            foreach (var file in form.Files.Where(f => f.ContentType?.Contains("json") == true))
            {
                using (var stream = file.OpenReadStream())
                {
                    await new CategoryOperations(new TraceWriterLog(_logger)).ImportCategoryAndRulesFile(stream);
                }
            }

            return CreateResponse(req, 202);
        }

        [Function("DeleteCategory")]
        public async Task<IActionResult> DeleteCategory(
            [HttpTrigger(AuthorizationLevel.Anonymous, "delete", Route = "category/{name}")] HttpRequest req,
            string name)
        {
            if (IsNotAuthenticated(req, _logger, out var res)) return res;

            int statusCode;
            try
            {
                await new CategoryOperations(new TraceWriterLog(_logger)).DeleteCategory(name);
                statusCode = 200;
            }
            catch (RequestFailedException requestFailed)
            {
                statusCode = requestFailed.Status;
            }

            return CreateResponse(req, statusCode);
        }

        [Function("ReadCategories")]
        public async Task<IActionResult> ReadCategories(
            [HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = "category")] HttpRequest req)
        {
            if (IsNotAuthenticated(req, _logger, out var res)) return res;

            var expandRules = req.Query.TryGetValue("$expand", out var expand) &&
                              expand.ToString().Equals("rules", System.StringComparison.OrdinalIgnoreCase);

            var result = await new CategoryOperations(new TraceWriterLog(_logger)).ReadCategories(expandRules);

            ApplyCors(req, req.HttpContext.Response);
            return new ContentResult
            {
                Content = JsonUtil.ToJsonString(result),
                ContentType = "application/json",
                StatusCode = 200
            };
        }

        [Function("ReadCategory")]
        public async Task<IActionResult> ReadCategory(
            [HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = "category/{name}")] HttpRequest req,
            string name)
        {
            if (IsNotAuthenticated(req, _logger, out var res)) return res;

            var category = await new CategoryOperations(new TraceWriterLog(_logger)).ReadCategory(name);
            return CreateResponse(req, 200, category);
        }
    }
}
