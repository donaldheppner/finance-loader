using System;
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

namespace FinanceLoader.Functions.Rule
{
    public static class CreateRule
    {
        [FunctionName("CreateRule")]
        public static async Task<HttpResponseMessage> Run([HttpTrigger(AuthorizationLevel.Anonymous, "put", Route = "rule")]HttpRequestMessage req, TraceWriter log)
        {
            log.Info("Creating a rule");

            var rule = await req.Content.ReadAsAsync<RuleValue>();

            // provide a guid if none available
            if (string.IsNullOrEmpty(rule.RuleId))
            {
                rule.RuleId = Guid.NewGuid().ToString("N");
            }

            // TODO: Rule validation, including: 
            // ... ensuring all regular expressions are valid
            // ... ensuring there is at least one constraint
            // ... ensuring there is a category

            log.Info("Creating rule: " + rule.RuleId + " for category: " + rule.Category);

            var client = AzureTableHelper.GetClient();
            HttpResponseMessage result;
            try
            {
                var tableResult = await AzureTableHelper.InsertOrReplace(client, RuleTable.TableName,
                    RuleTable.FromValue(AuthenticationUtil.GetNameIdentifier(), rule));

                log.Info("Created rule: " + rule.RuleId + " with status code: " + tableResult.HttpStatusCode);

                result = req.CreateResponse(HttpStatusCode.Created, new Uri(req.RequestUri, rule.RuleId).AbsoluteUri);
            }
            catch (StorageException storageException)
            {
                result =  req.CreateResponse(storageException.RequestInformation.HttpStatusCode);
                log.Error("Could not create rule: " + rule.RuleId + ", " + storageException.Message, storageException);
            }

            return result;
        }
    }
}
