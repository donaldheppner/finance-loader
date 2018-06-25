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
        public static async Task<HttpResponseMessage> Run([HttpTrigger(AuthorizationLevel.Anonymous, "post", Route = "category")]HttpRequestMessage req, TraceWriter log)
        {
            log.Info("Creating a new category.");

            var categoryName = await req.Content.ReadAsAsync<CategoryName>();

            log.Info("Creating category: " + categoryName);

            var client = AzureTableHelper.GetClient();

            int statusCode;
            try
            {
                var tableResult = await AzureTableHelper.InsertOrReplace(client, CategoryTable.TableName,
                    new CategoryTable(AuthenticationUtil.GetNameIdentifier(), categoryName.Name));
                statusCode = tableResult.HttpStatusCode;

                log.Info("Created category: " + categoryName);
            }
            catch (StorageException storageException)
            {
                statusCode = storageException.RequestInformation.HttpStatusCode;
                log.Error("Could not create category: " + categoryName + ", " + storageException.Message, storageException);
            }

            return req.CreateResponse(statusCode);
        }
    }
}
