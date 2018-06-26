using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Threading.Tasks;
using FinanceLoader.Functions.Tables;
using Microsoft.Azure.WebJobs;
using Microsoft.Azure.WebJobs.Extensions.Http;
using Microsoft.Azure.WebJobs.Host;
using Microsoft.WindowsAzure.Storage.Table;

namespace FinanceLoader.Functions.Rule
{
    public static class ReadRule
    {
        [FunctionName("ReadRule")]
        public static async Task<HttpResponseMessage> Run(
            [HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = "rule/{id?}")]HttpRequestMessage req, TraceWriter log, string id = null)
        {
            log.Info("Reading rules");

            if (id != null)
            {
                var result = await AzureTableHelper.Retrieve<RuleTable>(AzureTableHelper.GetClient(), RuleTable.TableName,
                    AuthenticationUtil.GetNameIdentifier(), id);

                return req.CreateResponse(HttpStatusCode.OK, result.ToValue());
            }
            else
            {
                var category = req.GetQueryNameValuePairs().FirstOrDefault(q => string.Compare(q.Key, "category", StringComparison.OrdinalIgnoreCase) == 0).Value;
                List<string> conditions = new List<string>
                {
                    TableQuery.GenerateFilterCondition(AzureTableHelper.PartitionKey, QueryComparisons.Equal, AuthenticationUtil.GetNameIdentifier())
                };

                if (!string.IsNullOrEmpty(category))
                {
                    conditions.Add(TableQuery.GenerateFilterCondition(nameof(RuleTable.Category), QueryComparisons.Equal, category));
                }

                var result = await AzureTableHelper.Retrieve<RuleTable>(AzureTableHelper.GetClient(), RuleTable.TableName, conditions);
                return req.CreateResponse(HttpStatusCode.OK, result.Select(r=>r.ToValue()));
            }
        }
    }
}
