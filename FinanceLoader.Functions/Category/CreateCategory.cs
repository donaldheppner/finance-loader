using System;
using System.Net;
using System.Net.Http;
using System.Threading.Tasks;
using FinanceLoader.Functions.Tables;
using Microsoft.Azure.WebJobs;
using Microsoft.Azure.WebJobs.Extensions.Http;
using Microsoft.Azure.WebJobs.Host;
using Microsoft.WindowsAzure.Storage;

namespace FinanceLoader.Functions.Category
{
    public static class CreateCategory
    {
        [FunctionName("CreateCategory")]
        public static async Task<HttpResponseMessage> Run([HttpTrigger(AuthorizationLevel.Anonymous, "put", Route = "category")]HttpRequestMessage req, TraceWriter log)
        {
            log.Info("Creating a new category.");

            var categoryName = await req.Content.ReadAsAsync<CategoryName>();

            log.Info("Creating category: " + categoryName);

            var client = AzureTableHelper.GetClient();
            HttpResponseMessage result;
            try
            {
                var tableResult = await AzureTableHelper.InsertOrReplace(client, CategoryTable.TableName,
                    new CategoryTable(AuthenticationUtil.GetNameIdentifier(), categoryName.Name));

                log.Info("Created category: " + categoryName + " with status code: " + tableResult.HttpStatusCode);

                result = req.CreateResponse(HttpStatusCode.Created, new Uri(req.RequestUri, categoryName.Name).AbsoluteUri);
            }
            catch (StorageException storageException)
            {
                log.Error("Could not create category: " + categoryName + ", " + storageException.Message, storageException);

                result = req.CreateResponse(storageException.RequestInformation.HttpStatusCode);
            }

            return result;
        }
    }
}
