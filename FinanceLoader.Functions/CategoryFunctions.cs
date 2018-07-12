using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Threading.Tasks;
using FinanceLoader.Functions.Tables;
using FinanceLoader.Functions.Values;
using Microsoft.Azure.WebJobs;
using Microsoft.Azure.WebJobs.Extensions.Http;
using Microsoft.Azure.WebJobs.Host;
using Microsoft.WindowsAzure.Storage;
using Microsoft.WindowsAzure.Storage.Table;
using Newtonsoft.Json;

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
                var tableResult = await AzureTableHelper.Delete(CategoryTable.TableName, new CategoryTable(AuthenticationUtil.NameIdentifier, name));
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
            if (req.Content.IsMimeMultipartContent())
            {
                // imports category and rules
                var provider = new MultipartMemoryStreamProvider();
                await req.Content.ReadAsMultipartAsync(provider);

                foreach (var file in provider.Contents)
                {
                    if (file.Headers.ContentType.MediaType.Contains("json"))
                    {
                        using (var reader = new StreamReader(await file.ReadAsStreamAsync()))
                        using (var jsonReader = new JsonTextReader(reader))
                        {
                            var serializer = new JsonSerializer();
                            var categories = serializer.Deserialize<CategoryValue[]>(jsonReader);
                            var rules = categories.SelectMany(c => c.Rules).ToList();
                            var newCategories = new HashSet<string>(categories.Select(c => c.Name));
                            
                            // deduplicate and load
                            var userConstraint = TableQuery.GenerateFilterCondition(AzureTableHelper.PartitionKey,
                                QueryComparisons.Equal, AuthenticationUtil.NameIdentifier);

                            // start by getting all existing categories
                            var categoryRows =
                                await AzureTableHelper.Query<CategoryTable>(CategoryTable.TableName, userConstraint);
                            var existingCategories = categoryRows.Select(c => c.Name);

                            var categoriesToAdd = newCategories.Except(existingCategories);

                            var ruleRows =
                                await AzureTableHelper.Query<RuleTable>(RuleTable.TableName, userConstraint);
                            var existingRules = ruleRows.Select(r => r.ToValue());

                            var rulesToAdd

                        }
                    }
                }
            }
            else
            {
                // creates one category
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

                    result = req.CreateResponse(HttpStatusCode.Created,
                        new Uri(req.RequestUri, categoryName.Name).AbsoluteUri);
                }
                catch (StorageException storageException)
                {
                    log.Error($"Could not create category: {categoryName}, {storageException.Message}",
                        storageException);
                    result = req.CreateResponse(storageException.RequestInformation.HttpStatusCode);
                }

                return result;
            }
        }

        [FunctionName("DeleteCategory")]
        public static async Task<HttpResponseMessage> DeleteCategory([HttpTrigger(AuthorizationLevel.Anonymous, "delete", Route = "category/{name}")]HttpRequestMessage req, TraceWriter log, string name)
        {
            log.Info($"Deleting category: {name}");

            int statusCode;
            try
            {
                var tableResult = await AzureTableHelper.Delete(CategoryTable.TableName, new CategoryTable(AuthenticationUtil.NameIdentifier, name));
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

            var pkConstraint =
                TableQuery.GenerateFilterCondition(AzureTableHelper.PartitionKey, QueryComparisons.Equal, userId);
            var categoryRows = await AzureTableHelper.Query<CategoryTable>(CategoryTable.TableName, pkConstraint);

            if (req.GetQueryNameValuePairs().Any(p => p.Key == "$expand" && p.Value == "rules"))
            {
                log.Info("Getting all the rules for all the categories");
                var ruleRows = await AzureTableHelper.Query<RuleTable>(RuleTable.TableName, pkConstraint);
                var ruleDictionary = new Dictionary<string, List<RuleValue>>();
                foreach (var rule in ruleRows.Select(r => r.ToValue()))
                {
                    if (ruleDictionary.TryGetValue(rule.Category, out var rules))
                    {
                        rules.Add(rule);
                    }
                    else
                    {
                        ruleDictionary.Add(rule.Category, new List<RuleValue> { rule });
                    }
                }

                return req.CreateResponse(HttpStatusCode.OK, ruleDictionary.Select(r => new CategoryValue
                {
                    Name = r.Key,
                    Rules = r.Value.ToArray()
                }));
            }
            else
            {
                return req.CreateResponse(HttpStatusCode.OK, categoryRows.Select(c => c.ToValue()));
            }
        }

        [FunctionName("ReadCategory")]
        public static async Task<HttpResponseMessage> ReadCategory([HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = "category/{name}")]HttpRequestMessage req, TraceWriter log, string name)
        {
            log.Info($"Reading category with name {name}");

            var category = await AzureTableHelper.Get<CategoryTable>(CategoryTable.TableName, AuthenticationUtil.NameIdentifier, name);

            return req.CreateResponse(HttpStatusCode.OK, category.ToValue());
        }
    }
}
