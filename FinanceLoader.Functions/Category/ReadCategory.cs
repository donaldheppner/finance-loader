using System.Linq;
using System.Net;
using System.Net.Http;
using System.Threading.Tasks;
using Microsoft.Azure.WebJobs;
using Microsoft.Azure.WebJobs.Extensions.Http;
using Microsoft.Azure.WebJobs.Host;
using Microsoft.WindowsAzure.Storage.Table;
using FinanceLoader.Functions.Tables;

namespace FinanceLoader.Functions.Category
{
    public static class ReadCategory
    {
        [FunctionName("ReadCategory")]
        public static async Task<HttpResponseMessage> Run([HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = "category")]HttpRequestMessage req, TraceWriter log)
        {
            log.Info("Reading categories");

            var userId = AuthenticationUtil.GetNameIdentifier();
            var client = AzureTableHelper.GetClient();

            var categories = await AzureTableHelper.Retrieve<CategoryTable>(client, CategoryTable.TableName,
                TableQuery.GenerateFilterCondition(AzureTableHelper.PartitionKey, QueryComparisons.Equal, userId));

            var result = categories.Select(c => c.CreateValue()).ToArray();

            return req.CreateResponse(HttpStatusCode.OK, result);
        }
    }
}
