using System;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Threading.Tasks;
using FinanceLoader.Common;
using Microsoft.Azure.WebJobs;
using Microsoft.Azure.WebJobs.Extensions.Http;
using Microsoft.Azure.WebJobs.Host;
using Microsoft.WindowsAzure.Storage;
using static FinanceLoader.Functions.FunctionsUtil;

namespace FinanceLoader.Functions
{
    public static class CategoryFunctions
    {
        private const string AllowedMethods = "GET, PUT, POST, DELETE, OPTIONS";

        /// <summary>
        /// Used to parse the category name as a post* parameter
        /// </summary>
        public class CategoryName
        {
            public string Name { get; set; }
        }

        [FunctionName("CategoriesPreFlight")]
        public static HttpResponseMessage PreFlight(
            [HttpTrigger(AuthorizationLevel.Anonymous, "options", Route = "category/{*any}")] HttpRequestMessage req,
            TraceWriter log)
        {
            return CreateResponse(req, HttpStatusCode.OK, allowedMethods: AllowedMethods);
        }

        [FunctionName("UpdateCategory")]
        public static async Task<HttpResponseMessage> UpdateCategory(
            [HttpTrigger(AuthorizationLevel.Anonymous, "put", Route = "category/{name}")] HttpRequestMessage req,
            TraceWriter log, string name)
        {
            if (IsNotAuthenticated(req, log, out var res)) return res;

            // read the new category name from the request
            var categoryName = await req.Content.ReadAsAsync<CategoryName>();
            var newCategory = categoryName.Name;
            if (string.IsNullOrEmpty(newCategory))
            {
                return req.CreateErrorResponse(HttpStatusCode.BadRequest, "new category name required");
            }

            try
            {
                await new CategoryOperations(new TraceWriterLog(log)).UpdateCategory(categoryName.Name, newCategory);
                return req.CreateResponse(HttpStatusCode.Accepted);
            }
            catch (StorageException storageException)
            {
                return req.CreateErrorResponse((HttpStatusCode)storageException.RequestInformation.HttpStatusCode, storageException.Message);
            }
        }

        [FunctionName("CreateCategory")]
        public static async Task<HttpResponseMessage> CreateCategory([HttpTrigger(AuthorizationLevel.Anonymous, "post", Route = "category")]HttpRequestMessage req, TraceWriter log)
        {
            if (IsNotAuthenticated(req, log, out var res)) return res;

            HttpResponseMessage result;

            if (req.Content.IsMimeMultipartContent())
            {
                // handle file upload
                result = await ImportCategoriesAndRules(req, log);
            }
            else
            {
                var categoryName = await req.Content.ReadAsAsync<CategoryName>();

                try
                {
                    await new CategoryOperations(new TraceWriterLog(log)).CreateCategory(categoryName.Name);
                    result = CreateResponse(req, HttpStatusCode.Created, new Uri(req.RequestUri, categoryName.Name).AbsoluteUri);
                }
                catch (StorageException storageException)
                {
                    log.Error($"Could not create category: {categoryName}, {storageException.Message}",
                        storageException);
                    result = CreateResponse(req, (HttpStatusCode)storageException.RequestInformation.HttpStatusCode);
                }
            }

            return result;
        }

        /// <summary>
        /// Handles import requests, when files are posted to the categories endpoint
        /// </summary>
        private static async Task<HttpResponseMessage> ImportCategoriesAndRules(HttpRequestMessage req, TraceWriter log)
        {
            if (IsNotAuthenticated(req, log, out var res)) return res;

            log.Info("Importing categories and rules");

            var provider = new MultipartMemoryStreamProvider();
            await req.Content.ReadAsMultipartAsync(provider);

            // get the files
            foreach (var file in provider.Contents.Where(f => f.Headers.ContentType.MediaType.Contains("json")))
            {
                using (var stream = await file.ReadAsStreamAsync())
                {
                    await new CategoryOperations(new TraceWriterLog(log)).ImportCategoryAndRulesFile(stream);
                }
            }

            return CreateResponse(req, HttpStatusCode.Accepted);
        }

        [FunctionName("DeleteCategory")]
        public static async Task<HttpResponseMessage> DeleteCategory([HttpTrigger(AuthorizationLevel.Anonymous, "delete", Route = "category/{name}")]HttpRequestMessage req, TraceWriter log, string name)
        {
            if (IsNotAuthenticated(req, log, out var res)) return res;

            int statusCode;
            try
            {
                await new CategoryOperations(new TraceWriterLog(log)).DeleteCategory(name);
                statusCode = (int)HttpStatusCode.OK;
            }
            catch (StorageException storageException)
            {
                statusCode = storageException.RequestInformation.HttpStatusCode;
            }

            return CreateResponse(req, statusCode);
        }

        [FunctionName("ReadCategories")]
        public static async Task<HttpResponseMessage> ReadCategories([HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = "category")]HttpRequestMessage req, TraceWriter log)
        {
            if (IsNotAuthenticated(req, log, out var res)) return res;

            bool expandRules = req.GetQueryNameValuePairs().Any(p => p.Key == "$expand" && p.Value == "rules");

            var result = await new CategoryOperations(new TraceWriterLog(log)).ReadCategories(expandRules);

            // creating JSON content forces Chrome to download as JSON
            var response = CreateResponse(req, HttpStatusCode.OK);
            response.Content = JsonUtil.ToJsonContent(result);

            return response;
        }

        [FunctionName("ReadCategory")]
        public static async Task<HttpResponseMessage> ReadCategory([HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = "category/{name}")]HttpRequestMessage req, TraceWriter log, string name)
        {
            if (IsNotAuthenticated(req, log, out var res)) return res;

            var category = await new CategoryOperations(new TraceWriterLog(log)).ReadCategory(name);

            return CreateResponse(req, HttpStatusCode.OK, category);
        }
    }
}
