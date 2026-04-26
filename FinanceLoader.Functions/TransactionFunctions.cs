using System.Linq;
using System.Threading.Tasks;
using FinanceLoader.Common;
using FinanceLoader.Common.Values;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json;
using static FinanceLoader.Functions.FunctionsUtil;

namespace FinanceLoader.Functions
{
    public class TransactionFunctions
    {
        private const string AllowedMethods = "GET, PUT, POST, OPTIONS";
        private const long MaxUploadBytes = 5 * 1024 * 1024;

        private readonly ILogger<TransactionFunctions> _logger;

        public TransactionFunctions(ILogger<TransactionFunctions> logger)
        {
            _logger = logger;
        }

        public class TransactionOverrideValue
        {
            [JsonProperty("category")]
            public string CategoryOverride { get; set; }

            [JsonProperty("tags")]
            public string[] TagsOverride { get; set; }
        }

        [Function("TransactionsPreFlight")]
        public IActionResult PreFlight(
            [HttpTrigger(AuthorizationLevel.Anonymous, "options", Route = "transaction/{*any}")] HttpRequest req)
        {
            return CreateResponse(req, 200, allowedMethods: AllowedMethods);
        }

        #region Transaction CRUD

        [Function("ReadTransactions")]
        public async Task<IActionResult> ReadTransactions(
            [HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = "transaction")] HttpRequest req)
        {
            if (IsNotAuthenticated(req, _logger, out var res)) return res;

            var operations = new TransactionOperations(new TraceWriterLog(_logger));

            var result = req.Query.TryGetValue("query", out var query)
                ? await operations.QueryTransactions(query.ToString())
                : await operations.ReadTransactions();

            return CreateResponse(req, 200, result);
        }

        [Function("UpdateTransaction")]
        public async Task<IActionResult> UpdateTransaction(
            [HttpTrigger(AuthorizationLevel.Anonymous, "put", Route = "transaction/{id}")] HttpRequest req,
            string id)
        {
            if (IsNotAuthenticated(req, _logger, out var res)) return res;

            var overrides = await ReadJsonAsync<TransactionOverrideValue>(req);

            await new TransactionOperations(new TraceWriterLog(_logger))
                .UpdateTransaction(id, overrides.CategoryOverride, overrides.TagsOverride);

            return CreateResponse(req, 200);
        }

        #endregion

        /// <summary>
        /// Takes transactions from the queue, deduplicates them, and loads them into the transactions table
        /// </summary>
        [Function("ProcessTransactions")]
        public async Task ProcessTransactions(
            [QueueTrigger(ResourceNames.TransactionRecordsQueue, Connection = ResourceNames.StorageConfiguration)] string myQueueItem)
        {
            _logger.LogInformation("Deduplicating and loading transactions");

            var userTransactionValues = JsonUtil.FromJsonString<UserTransactionsValue>(myQueueItem);
            var userId = userTransactionValues.UserId;

            await new TransactionOperations(new TraceWriterLog(_logger))
                .LoadTransactions(userId, userTransactionValues.Transactions);
        }

        /// <summary>
        /// Queue Transactions (Queue Trigger from saved file queue) Puts raw records in queue
        /// </summary>
        [Function("QueueTransactions")]
        public async Task QueueTransactions(
            [QueueTrigger(ResourceNames.TransactionFilesQueue, Connection = ResourceNames.StorageConfiguration)] string transactionFileMessage)
        {
            _logger.LogInformation("Processing transaction file from queue: {Message}", transactionFileMessage);

            var message = JsonUtil.FromJsonString<TransactionFileMessageValue>(transactionFileMessage);

            await new TransactionOperations(new TraceWriterLog(_logger))
                .LoadTransactions(message.UserId, message.BlobName, message.OriginalFileName);
        }

        #region Test Rule

        [Function("TestRule")]
        public async Task<IActionResult> TestRule(
            [HttpTrigger(AuthorizationLevel.Anonymous, "post", Route = "transaction/testRule")] HttpRequest req)
        {
            if (IsNotAuthenticated(req, _logger, out var res)) return res;

            var rule = await ReadJsonAsync<RuleValue>(req);

            if (RuleOperations.IsValid(rule, out var errorMessage))
            {
                var matchingTransactions = await new TransactionOperations(new TraceWriterLog(_logger)).FindMatchingTransactions(rule);
                return CreateResponse(req, 200, matchingTransactions);
            }

            return CreateResponse(req, 400, errorMessage);
        }

        #endregion

        /// <summary>
        /// Currently just saves the file and queues a message.
        /// </summary>
        [Function("SaveTransactionFile")]
        public async Task<IActionResult> SaveTransactionFile(
            [HttpTrigger(AuthorizationLevel.Anonymous, "post", Route = "transaction")] HttpRequest req)
        {
            if (IsNotAuthenticated(req, _logger, out var res)) return res;

            _logger.LogInformation("Saving transaction upload");

            if (!req.HasFormContentType)
            {
                return CreateResponse(req, 400, "Only mime multipart requests accepted");
            }

            var form = await req.ReadFormAsync();
            var file = form.Files.FirstOrDefault();
            if (file == null)
            {
                return CreateResponse(req, 400, "No content found in request");
            }

            if (file.Length > MaxUploadBytes)
            {
                _logger.LogInformation("File is too large");
                return CreateResponse(req, 400, "File too large");
            }

            var fileName = file.FileName?.Trim('"', '\'', ' ');
            _logger.LogInformation("Filename is: {FileName}", fileName);

            using (var stream = file.OpenReadStream())
            {
                await new TransactionOperations(new TraceWriterLog(_logger)).SaveTransactionFile(stream, fileName);
            }

            return CreateResponse(req, 202);
        }
    }
}
