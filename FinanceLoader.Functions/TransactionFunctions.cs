using FinanceLoader.Common;
using FinanceLoader.Common.Values;
using Microsoft.Azure.WebJobs;
using Microsoft.Azure.WebJobs.Extensions.Http;
using Microsoft.Azure.WebJobs.Host;
using Newtonsoft.Json;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Threading.Tasks;
using static FinanceLoader.Functions.FunctionsUtil;

namespace FinanceLoader.Functions
{
    public static class TransactionFunctions
    {
        private const string AllowedMethods = "GET, PUT, POST, OPTIONS";

        [FunctionName("TransactionsPreFlight")]
        public static HttpResponseMessage PreFlight(
            [HttpTrigger(AuthorizationLevel.Anonymous, "options", Route = "transaction/{*any}")] HttpRequestMessage req,
            TraceWriter log)
        {
            return CreateResponse(req, HttpStatusCode.OK, allowedMethods: AllowedMethods);
        }

        #region Transaction CRUD

        [FunctionName("ReadTransactions")]
        public static async Task<HttpResponseMessage> ReadTransactions([HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = "transaction")]HttpRequestMessage req, TraceWriter log)
        {
            if (IsNotAuthenticated(req, log, out var res))
            {
                return res;
            }

            var transactions = await new TransactionOperations(new TraceWriterLog(log)).ReadTransactions();

            return CreateResponse(req, HttpStatusCode.OK, transactions);
        }

        public class TransactionOverrideValue
        {
            [JsonProperty("category")]
            public string CategoryOverride { get; set; }

            [JsonProperty("tags")]
            public string[] TagsOverride { get; set; }
        }

        [FunctionName("UpdateTransaction")]
        public static async Task<HttpResponseMessage> UpdateTransaction([HttpTrigger(AuthorizationLevel.Anonymous, "put", Route = "transaction/{id}")]HttpRequestMessage req, TraceWriter log, string id)
        {
            if (IsNotAuthenticated(req, log, out var res))
            {
                return res;
            }

            var overrides = await req.Content.ReadAsAsync<TransactionOverrideValue>();

            await new TransactionOperations(new TraceWriterLog(log)).UpdateTransaction(id, overrides.CategoryOverride, overrides.TagsOverride);

            return CreateResponse(req, HttpStatusCode.OK);
        }

        #endregion

        #region Process Transactions (Queue Trigger) Deduplicate and Load

        /// <summary>
        /// Takes transactions from the queue, deduplicates them, and loads them into the transactions table
        /// </summary>
        [FunctionName("ProcessTransactions")]
        public static async Task ProcessTransactions([QueueTrigger(ResourceNames.TransactionRecordsQueue, Connection = ResourceNames.StorageConfiguration)]string myQueueItem, TraceWriter log)
        {
            log.Info("Deduplicating and loading transactions");

            var userTransactionValues = JsonUtil.FromJsonString<UserTransactionsValue>(myQueueItem);
            var userId = userTransactionValues.UserId;

            await new TransactionOperations(new TraceWriterLog(log)).DeduplicateAndLoad(userId, userTransactionValues.Transactions);
        }

        #endregion

        #region Queue Transactions (Queue Trigger) Puts raw records in queue


        [FunctionName("QueueTransactions")]
        public static async Task QueueTransactions([QueueTrigger(ResourceNames.TransactionFilesQueue, Connection = ResourceNames.StorageConfiguration)]string transactionFileMessage, TraceWriter log)
        {
            log.Info($"Processing transaction file from queue: {transactionFileMessage}");

            var message = JsonUtil.FromJsonString<TransactionFileMessageValue>(transactionFileMessage);

            await new TransactionOperations(new TraceWriterLog(log)).QueueTransactions(message.UserId, message.BlobName);
        }

        #endregion

        #region Test Rule

        [FunctionName("TestRule")]
        public static async Task<HttpResponseMessage> TestRule(
            [HttpTrigger(AuthorizationLevel.Anonymous, "post", Route = "transaction/testRule")] HttpRequestMessage req,
            TraceWriter log)
        {
            if (IsNotAuthenticated(req, log, out var res))
            {
                return res;
            }

            HttpResponseMessage result;

            var rule = await req.Content.ReadAsAsync<RuleValue>();

            if (RuleFunctions.IsValid(req, rule, out var errorMessage))
            {
                var matchingTransactions = await new TransactionOperations(new TraceWriterLog(log)).FindMatchingTransactions(rule);
                result = CreateResponse(req, HttpStatusCode.OK, matchingTransactions);
            }
            else
            {
                result = req.CreateErrorResponse(HttpStatusCode.BadRequest, errorMessage);
            }

            return result;
        }

        #endregion

        [FunctionName("LoadTransactions")]
        public static async Task<HttpResponseMessage> LoadTransactions([HttpTrigger(AuthorizationLevel.Anonymous, "post", Route = "transaction")]HttpRequestMessage req, TraceWriter log)
        {
            if (IsNotAuthenticated(req, log, out var res))
            {
                return res;
            }

            log.Info("Saving transaction upload");

            HttpResponseMessage result;

            if (req.Content.IsMimeMultipartContent())
            {
                var provider = new MultipartMemoryStreamProvider();
                await req.Content.ReadAsMultipartAsync(provider);

                if (provider.Contents.Count == 0)
                {
                    result = req.CreateErrorResponse(HttpStatusCode.BadRequest, "No content found in request");
                }
                else
                {
                    var file = provider.Contents.First();
                    if (file.Headers.ContentLength > 5 * 1024 * 1024)
                    {
                        result = req.CreateErrorResponse(HttpStatusCode.BadRequest, "File too large");
                        log.Info("File is too large");
                    }
                    else
                    {
                        var fileName = file.Headers.ContentDisposition.FileName;
                        log.Info($"Filename is: {fileName}");

                        using (var stream = await file.ReadAsStreamAsync())
                        {
                            if (await new TransactionOperations(new TraceWriterLog(log)).LoadTransactionFile(stream, fileName))
                            {
                                result = req.CreateResponse(HttpStatusCode.Accepted);
                            }
                            else
                            {
                                result = req.CreateErrorResponse(HttpStatusCode.BadRequest, "Format not supported");
                            }
                        }
                    }
                }
            }
            else
            {
                result = req.CreateErrorResponse(HttpStatusCode.BadRequest, "Only mime multipart requests accepted");
            }

            return result;
        }
    }
}
