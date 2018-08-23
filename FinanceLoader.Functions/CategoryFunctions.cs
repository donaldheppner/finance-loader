using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Threading.Tasks;
using FinanceLoader.Common;
using FinanceLoader.Common.Tables;
using FinanceLoader.Common.Values;
using Microsoft.Azure.WebJobs;
using Microsoft.Azure.WebJobs.Extensions.Http;
using Microsoft.Azure.WebJobs.Host;
using Microsoft.WindowsAzure.Storage;
using Microsoft.WindowsAzure.Storage.Table;
using Newtonsoft.Json;

using static FinanceLoader.Functions.FunctionsUtil;
using static FinanceLoader.Functions.AuthenticationUtil;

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
                var tableResult = await AzureTableHelper.Delete(CategoryTable.TableName, new CategoryTable(NameIdentifier, name));
                log.Verbose($"Category deleted as part of update: {tableResult.HttpStatusCode}");

                // create a new category
                tableResult = await AzureTableHelper.InsertOrReplace(CategoryTable.TableName, new CategoryTable(NameIdentifier, newCategory));
                log.Verbose($"Category created as part of update: {tableResult.HttpStatusCode}");

                // get the rules affected
                var rules = await AzureTableHelper.Query<RuleTable>(RuleTable.TableName,
                    TableQuery.GenerateFilterCondition(AzureTableHelper.PartitionKey, QueryComparisons.Equal, NameIdentifier),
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
            if (IsNotAuthenticated(req, log, out var res)) return res;

            HttpResponseMessage result;

            if (req.Content.IsMimeMultipartContent())
            {
                // handle file upload
                result = await ImportCategoriesAndRules(req, log);
            }
            else
            {
                // creates one category
                log.Info("Creating a new category.");

                var categoryName = await req.Content.ReadAsAsync<CategoryName>();

                log.Info($"Creating category: {categoryName}");

                try
                {
                    // insert or replace can be used safely here since the category name is the rowkey
                    var tableResult = await AzureTableHelper.InsertOrReplace(CategoryTable.TableName,
                        new CategoryTable(NameIdentifier, categoryName.Name));

                    log.Info($"Created category: {categoryName} with status code: {tableResult.HttpStatusCode}");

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

            foreach (var file in provider.Contents.Where(f => f.Headers.ContentType.MediaType.Contains("json")))
            {
                // using hashsets here strips any duplicates from the uploaded set
                // no ID is used to ensure no functional duplication
                // NOTE: if two functionally equiavlent rules are uploaded, one with and ID and one without, it will keep the first one encountered
                var uploadedRules = new HashSet<RuleValue>(new RuleValue.ComparerNoId());
                var uploadedCategories = new HashSet<string>();
                using (var reader = new StreamReader(await file.ReadAsStreamAsync()))
                using (var jsonReader = new JsonTextReader(reader))
                {
                    var serializer = new JsonSerializer();
                    var categories = serializer.Deserialize<CategoryValue[]>(jsonReader);
                    uploadedRules.UnionWith(categories.SelectMany(c => c.Rules));
                    uploadedCategories.UnionWith(categories.Select(c => c.Name));

                    log.Info($"{categories.Length} categories and {uploadedRules.Count} unique rules uploaded");
                }

                // deduplicate and load
                var userConstraint = TableQuery.GenerateFilterCondition(AzureTableHelper.PartitionKey,
                    QueryComparisons.Equal, NameIdentifier);

                // start by getting all existing categories
                var categoryRows =
                    await AzureTableHelper.Query<CategoryTable>(CategoryTable.TableName, userConstraint);
                var existingCategories = categoryRows.Select(c => c.Name);

                uploadedCategories
                    .ExceptWith(existingCategories); // categories are easy, they are just a name, and that name is the key

                if (uploadedCategories.Count > 0)
                {
                    var categoryInsertResult = await AzureTableHelper.Insert(CategoryTable.TableName,
                        uploadedCategories.Select(c => new CategoryTable(NameIdentifier, c))
                            .ToList());

                    log.Info($"Inserted {categoryInsertResult.Count} unique categories");
                }
                else
                {
                    log.Info("No unique categories to insert");
                }

                // there are two use-cases for rules: new rules, with no existing ID, and updates to existing rules that have an id
                // also, we don't want to create duplicate rules if someone is loading something with the same criteria but no id
                var ruleRows = await AzureTableHelper.Query<RuleTable>(RuleTable.TableName, userConstraint);
                var existingRules = ruleRows.Select(r => r.ToValue());

                // this gets rid of all rules that are functionally equivalent to an existing rule
                uploadedRules.ExceptWith(existingRules);
                if (uploadedRules.Count > 0)
                {
                    var rulesTables = new List<RuleTable>();
                    foreach (var rule in uploadedRules)
                    {
                        if (string.IsNullOrEmpty(rule.RuleId))
                        {
                            rule.RuleId = AzureTableHelper.NewId;
                        }
                        rulesTables.Add(RuleTable.FromValue(NameIdentifier, rule));
                    }

                    var rulesInsertResult = await AzureTableHelper.InsertOrMerge(RuleTable.TableName, rulesTables);
                    log.Info($"Inserted/merged {rulesInsertResult.Count} unique rules");
                }
                else
                {
                    log.Info("No unique rules to insert");
                }
            }

            return CreateResponse(req, HttpStatusCode.Accepted);
        }

        [FunctionName("DeleteCategory")]
        public static async Task<HttpResponseMessage> DeleteCategory([HttpTrigger(AuthorizationLevel.Anonymous, "delete", Route = "category/{name}")]HttpRequestMessage req, TraceWriter log, string name)
        {
            if (IsNotAuthenticated(req, log, out var res)) return res;

            log.Info($"Deleting category: {name}");

            int statusCode;
            try
            {
                var tableResult = await AzureTableHelper.Delete(CategoryTable.TableName, new CategoryTable(NameIdentifier, name));
                statusCode = tableResult.HttpStatusCode;

                log.Info($"Deleted category: {name}");
            }
            catch (StorageException storageException)
            {
                log.Error($"Could not delete category: {name}, {storageException.Message}", storageException);
                statusCode = storageException.RequestInformation.HttpStatusCode;
            }

            return CreateResponse(req, statusCode);
        }

        [FunctionName("ReadCategories")]
        public static async Task<HttpResponseMessage> ReadCategories([HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = "category")]HttpRequestMessage req, TraceWriter log)
        {
            if (IsNotAuthenticated(req, log, out var res)) return res;

            log.Info("Reading categories");

            HttpResponseMessage response;

            var pkConstraint =
                TableQuery.GenerateFilterCondition(AzureTableHelper.PartitionKey, QueryComparisons.Equal, NameIdentifier);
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

                // creating JSON content forces Chrome to download as JSON
                response = CreateResponse(req, HttpStatusCode.OK);
                response.Content = JsonUtil.ToJsonContent(ruleDictionary.Select(r => new CategoryValue
                {
                    Name = r.Key,
                    Rules = r.Value.ToArray()
                }));
            }
            else
            {
                response = CreateResponse(req, HttpStatusCode.OK, categoryRows.Select(c => c.ToValue()));
            }

            return response;
        }

        [FunctionName("ReadCategory")]
        public static async Task<HttpResponseMessage> ReadCategory([HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = "category/{name}")]HttpRequestMessage req, TraceWriter log, string name)
        {
            if (IsNotAuthenticated(req, log, out var res)) return res;

            log.Info($"Reading category with name {name}");

            var category = await AzureTableHelper.Get<CategoryTable>(CategoryTable.TableName, NameIdentifier, name);

            return CreateResponse(req, HttpStatusCode.OK, category.ToValue());
        }
    }
}
