using System;
using System.Net.Http;
using System.Threading.Tasks;
using FinanceLoader.Functions.Tables;
using Microsoft.Azure.WebJobs;
using Microsoft.Azure.WebJobs.Extensions.Http;
using Microsoft.Azure.WebJobs.Host;
using Microsoft.WindowsAzure.Storage;
using Newtonsoft.Json;

namespace FinanceLoader.Functions.Category
{
    public static class CreateCategory
    {
        public class CategoryName
        {
            public string Name { get; set; }
        }

        [FunctionName("CreateCategory")]
        public static async Task<HttpResponseMessage> Run([HttpTrigger(AuthorizationLevel.Anonymous, "post", Route = "category")]HttpRequestMessage req, TraceWriter log)
        {
            log.Info("Creating a new category.");

            var categoryName = await req.Content.ReadAsAsync<CategoryName>();

            log.Info("Creating category: " + categoryName);

            var client = AzureTableHelper.GetClient();
            var tableResult = await AzureTableHelper.Insert(client, CategoryTable.TableName, new CategoryTable(AuthenticationUtil.GetNameIdentifier(), categoryName.Name));

            return req.CreateResponse(tableResult.HttpStatusCode);
        }
    }
}
