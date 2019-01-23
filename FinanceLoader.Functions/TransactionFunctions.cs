using System;
using FinanceLoader.Common;
using FinanceLoader.Common.Values;
using Microsoft.Azure.WebJobs;
using Microsoft.Azure.WebJobs.Extensions.Http;
using Microsoft.Azure.WebJobs.Host;
using Newtonsoft.Json;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Microsoft.WindowsAzure.Storage.Table;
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

        private static readonly string[] EquivalentOperators = {
            QueryComparisons.Equal,
            QueryComparisons.GreaterThan,
            QueryComparisons.GreaterThanOrEqual,
            QueryComparisons.LessThan,
            QueryComparisons.LessThanOrEqual,
            QueryComparisons.NotEqual
        };

        private static readonly string[] StringOperators =
        {
            "startswith",
            "endswith",
            "contains"
        };

        [FunctionName("ReadTransactions")]
        public static async Task<HttpResponseMessage> ReadTransactions([HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = "transaction")]HttpRequestMessage req, TraceWriter log)
        {
            if (IsNotAuthenticated(req, log, out var res))
            {
                return res;
            }

            var queryParameters = req.GetQueryNameValuePairs().ToDictionary(q => q.Key, q => q.Value);
            if (queryParameters.TryGetValue("query", out var query))
            {
                foreach (var clause in query.Split(new[] {" and "}, StringSplitOptions.RemoveEmptyEntries))
                {
                    
                }
                //var clausesRegex = new Regex(@"")
            }
            // date, description, debit, credit
            log.Verbose($"query: {queryParameters["query"]}");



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

        /// <summary>
        /// Queue Transactions (Queue Trigger from saved file queue) Puts raw records in queue
        /// </summary>
        [FunctionName("QueueTransactions")]
        public static async Task QueueTransactions([QueueTrigger(ResourceNames.TransactionFilesQueue, Connection = ResourceNames.StorageConfiguration)]string transactionFileMessage, TraceWriter log)
        {
            log.Info($"Processing transaction file from queue: {transactionFileMessage}");

            var message = JsonUtil.FromJsonString<TransactionFileMessageValue>(transactionFileMessage);

            await new TransactionOperations(new TraceWriterLog(log)).QueueTransactions(message.UserId, message.BlobName, message.OriginalFileName);
        }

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

            if (RuleOperations.IsValid(rule, out var errorMessage))
            {
                var matchingTransactions = await new TransactionOperations(new TraceWriterLog(log)).FindMatchingTransactions(rule);
                result = CreateResponse(req, HttpStatusCode.OK, matchingTransactions);
            }
            else
            {
                result = CreateResponse(req, HttpStatusCode.BadRequest, errorMessage);
            }

            return result;
        }

        #endregion

        /// <summary>
        /// Currently just saves the file and queues a message.
        /// </summary>
        [FunctionName("SaveTransactionFile")]
        public static async Task<HttpResponseMessage> SaveTransactionFile([HttpTrigger(AuthorizationLevel.Anonymous, "post", Route = "transaction")]HttpRequestMessage req, TraceWriter log)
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
                    result = CreateResponse(req, HttpStatusCode.BadRequest, "No content found in request");
                }
                else
                {
                    var file = provider.Contents.First();
                    if (file.Headers.ContentLength > 5 * 1024 * 1024)
                    {
                        result = CreateResponse(req, HttpStatusCode.BadRequest, "File too large");
                        log.Info("File is too large");
                    }
                    else
                    {
                        var fileName = file.Headers.ContentDisposition.FileName.Trim('\"', '\'', ' ');
                        log.Info($"Filename is: {fileName}");

                        using (var stream = await file.ReadAsStreamAsync())
                        {
                            if (await new TransactionOperations(new TraceWriterLog(log)).SaveTransactionFile(stream, fileName))
                            {
                                result = CreateResponse(req, HttpStatusCode.Accepted);
                            }
                            else
                            {
                                result = CreateResponse(req, HttpStatusCode.BadRequest, "Format not supported");
                            }
                        }
                    }
                }
            }
            else
            {
                result = CreateResponse(req, HttpStatusCode.BadRequest, "Only mime multipart requests accepted");
            }

            return result;
        }
    }
}
