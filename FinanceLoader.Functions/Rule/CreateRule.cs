using System;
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

            // rule validation
            if (string.IsNullOrEmpty(rule.Category))
            {
                return req.CreateErrorResponse(HttpStatusCode.BadRequest, "rule category is required");
            }

            if (string.IsNullOrEmpty(rule.Description) && string.IsNullOrEmpty(rule.Source) && rule.Credit == null &&
                rule.Debit == null && rule.Balance == null)
            {
                return req.CreateErrorResponse(HttpStatusCode.BadRequest, "rule must have at least one condition");
            }

            // provide a guid if one wasn't provided
            if (string.IsNullOrEmpty(rule.RuleId))
            {
                rule.RuleId = Guid.NewGuid().ToString("N");
            }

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
