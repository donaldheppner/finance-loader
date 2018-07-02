using System;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Threading.Tasks;
using FinanceLoader.Functions.Tables;
using Microsoft.Azure.WebJobs;
using Microsoft.Azure.WebJobs.Extensions.Http;
using Microsoft.Azure.WebJobs.Host;
using Microsoft.WindowsAzure.Storage;
using Microsoft.WindowsAzure.Storage.Table;

namespace FinanceLoader.Functions
{
    public static class CategoryFunctions
    {
        /// <summary>
        /// Used to parse the category name as a post* parameter
        /// </summary>
        public class CategoryName
        {
            public string Name { get; set; }
        }

        [FunctionName("UpdateCategory")]
        public static async Task<HttpResponseMessage> UpdateCategory(
            [HttpTrigger(AuthorizationLevel.Anonymous, "put", Route = "category/{name}")] HttpRequestMessage req,
            TraceWriter log, string name)
        {
            log.Info($"Updating category: {name}");

            var categoryName = await req.Content.ReadAsAsync<CategoryName>();
            var newCategory = categoryName.Name;
            if (string.IsNullOrEmpty(newCategory))
            {
                return req.CreateErrorResponse(HttpStatusCode.BadRequest, "new category name required");
            }

            log.Info($"Updating category: {name} to {newCategory}");

            HttpResponseMessage result;
            try
            {
                // delete the category
                var tableResult = await AzureTableHelper.Delete(CategoryTable.TableName, new CategoryTable(AuthenticationUtil.NameIdentifier, name) { ETag = "*" });
                log.Verbose($"Category deleted as part of update: {tableResult.HttpStatusCode}");

                // create a new category
                tableResult = await AzureTableHelper.InsertOrReplace(CategoryTable.TableName, new CategoryTable(AuthenticationUtil.NameIdentifier, newCategory));
                log.Verbose($"Category created as part of update: {tableResult.HttpStatusCode}");

                // get the rules affected
                var rules = await AzureTableHelper.Query<RuleTable>(RuleTable.TableName,
                    TableQuery.GenerateFilterCondition(AzureTableHelper.PartitionKey, QueryComparisons.Equal, AuthenticationUtil.NameIdentifier),
                    TableQuery.GenerateFilterCondition(nameof(RuleTable.Category), QueryComparisons.Equal, name));

                foreach (var rule in rules)
                {
                    log.Verbose($"Updating rule: {rule.RuleId}");
                    rule.Category = newCategory;
                    tableResult = await AzureTableHelper.Merge(RuleTable.TableName, rule);
                    log.Verbose($"Updated rule: {rule.RuleId}: ${tableResult.HttpStatusCode}");
                }

                log.Info($"Updated category: {name}");
                result = req.CreateResponse(HttpStatusCode.Accepted);
            }
            catch (StorageException storageException)
            {
                log.Error($"Could not update category: {name}, {storageException.Message}", storageException);

                result = req.CreateErrorResponse((HttpStatusCode)storageException.RequestInformation.HttpStatusCode, storageException.Message);
            }

            return result;
        }

        [FunctionName("CreateCategory")]
        public static async Task<HttpResponseMessage> CreateCategory([HttpTrigger(AuthorizationLevel.Anonymous, "post", Route = "category")]HttpRequestMessage req, TraceWriter log)
        {
            log.Info("Creating a new category.");

            var categoryName = await req.Content.ReadAsAsync<CategoryName>();

            log.Info($"Creating category: {categoryName}");

            HttpResponseMessage result;
            try
            {
                // insert or replace can be used safely here since the category name is the rowkey
                var tableResult = await AzureTableHelper.InsertOrReplace(CategoryTable.TableName,
                    new CategoryTable(AuthenticationUtil.NameIdentifier, categoryName.Name));

                log.Info($"Created category: {categoryName} with status code: {tableResult.HttpStatusCode}");

                result = req.CreateResponse(HttpStatusCode.Created, new Uri(req.RequestUri, categoryName.Name).AbsoluteUri);
            }
            catch (StorageException storageException)
            {
                log.Error($"Could not create category: {categoryName}, {storageException.Message}", storageException);
                result = req.CreateResponse(storageException.RequestInformation.HttpStatusCode);
            }

            return result;
        }

        [FunctionName("DeleteCategory")]
        public static async Task<HttpResponseMessage> DeleteCategory([HttpTrigger(AuthorizationLevel.Anonymous, "delete", Route = "category/{name}")]HttpRequestMessage req, TraceWriter log, string name)
        {
            log.Info($"Deleting category: {name}");

            int statusCode;
            try
            {
                var tableResult = await AzureTableHelper.Delete(CategoryTable.TableName, new CategoryTable(AuthenticationUtil.NameIdentifier, name) { ETag = "*" });
                statusCode = tableResult.HttpStatusCode;

                log.Info($"Deleted category: {name}");
            }
            catch (StorageException storageException)
            {
                log.Error($"Could not delete category: {name}, {storageException.Message}", storageException);
                statusCode = storageException.RequestInformation.HttpStatusCode;
            }

            return req.CreateResponse(statusCode);
        }

        [FunctionName("ReadCategories")]
        public static async Task<HttpResponseMessage> ReadCategories([HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = "category")]HttpRequestMessage req, TraceWriter log)
        {
            log.Info("Reading categories");

            var userId = AuthenticationUtil.NameIdentifier;

            var categories = await AzureTableHelper.Query<CategoryTable>(CategoryTable.TableName,
                TableQuery.GenerateFilterCondition(AzureTableHelper.PartitionKey, QueryComparisons.Equal, userId));

            return req.CreateResponse(HttpStatusCode.OK, categories.Select(c => c.CreateValue()));
        }

        [FunctionName("ReadCategory")]
        public static async Task<HttpResponseMessage> ReadCategory([HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = "category/{name}")]HttpRequestMessage req, TraceWriter log, string name)
        {
            log.Info($"Reading category with name {name}");

            var category = await AzureTableHelper.Get<CategoryTable>(CategoryTable.TableName, AuthenticationUtil.NameIdentifier, name);

            return req.CreateResponse(HttpStatusCode.OK, category.CreateValue());
        }
    }
}
