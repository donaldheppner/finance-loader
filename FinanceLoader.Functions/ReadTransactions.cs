using System.Linq;
using System.Net;
using System.Net.Http;
using System.Threading.Tasks;
using FinanceLoader.Functions.Tables;
using Microsoft.Azure.WebJobs;
using Microsoft.Azure.WebJobs.Extensions.Http;
using Microsoft.Azure.WebJobs.Host;
using Microsoft.WindowsAzure.Storage.Table;

namespace FinanceLoader.Functions
{
    public static class TransactionFunctions
    {
        [FunctionName("ReadTransactions")]
        public static async Task<HttpResponseMessage> ReadTransactions([HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = "transactions")]HttpRequestMessage req, TraceWriter log)
        {
            log.Info("Reading transactions");

            var result = await AzureTableHelper.Query<TransactionTable>(
                TransactionTable.TableName,
                TableQuery.GenerateFilterCondition(AzureTableHelper.PartitionKey, QueryComparisons.Equal, AuthenticationUtil.NameIdentifier));
            return req.CreateResponse(HttpStatusCode.OK, result.Select(t => t.ToValue()));
        }
    }
}
