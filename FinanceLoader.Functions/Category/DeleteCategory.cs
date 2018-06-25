using System.Net.Http;
using System.Threading.Tasks;
using FinanceLoader.Functions.Tables;
using Microsoft.Azure.WebJobs;
using Microsoft.Azure.WebJobs.Extensions.Http;
using Microsoft.Azure.WebJobs.Host;
using Microsoft.WindowsAzure.Storage;

namespace FinanceLoader.Functions.Category
{
    public static class DeleteCategory
    {
        [FunctionName("DeleteCategory")]
        public static async Task<HttpResponseMessage> Run([HttpTrigger(AuthorizationLevel.Anonymous, "delete", Route = "category")]HttpRequestMessage req, TraceWriter log)
        {
            log.Info("Deleting a new category.");

            var categoryName = await req.Content.ReadAsAsync<CategoryName>();

            log.Info("Deleting category: " + categoryName);

            var client = AzureTableHelper.GetClient();

            int statusCode;
            try
            {
                var tableResult = await AzureTableHelper.Delete(client, CategoryTable.TableName, new CategoryTable(AuthenticationUtil.GetNameIdentifier(), categoryName.Name) {ETag = "*"});
                statusCode = tableResult.HttpStatusCode;

                log.Info("Deleted category: " + categoryName);
            }
            catch (StorageException storageException)
            {
                statusCode = storageException.RequestInformation.HttpStatusCode;
                log.Error("Could not delete category: " + categoryName + ", " + storageException.Message, storageException);
            }

            return req.CreateResponse(statusCode);

        }
    }
}
