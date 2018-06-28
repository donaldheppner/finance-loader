using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using FinanceLoader.Functions.Parser;
using FinanceLoader.Functions.Values;
using Microsoft.Azure.WebJobs;
using Microsoft.Azure.WebJobs.Host;
using Newtonsoft.Json;

namespace FinanceLoader.Functions
{
    public static class QueueTransactions
    {
        /// <summary>
        /// Aggregates transactions into sets whose total serialized length does not exceed the limit of a queue message
        /// </summary>
        private class TransactionList
        {
            private const int CharLimit = 8 * 1024; // 8K characters is well below the 64KB limit on queue messages; UTF-8 characters can be up to 4 bytes

            private readonly List<string> _transactions = new List<string>();
            private int _transactionLength;

            private readonly string _userId;

            public TransactionList(string userId)
            {
                _userId = userId;
            }

            public TransactionList(string userId, TransactionValue transactionValue) : this(userId)
            {
                TryAddTransaction(transactionValue);
            }

            public bool TryAddTransaction(TransactionValue transactionValue)
            {
                var transaction = JsonConvert.SerializeObject(transactionValue, new JsonSerializerSettings { NullValueHandling = NullValueHandling.Ignore });

                if (transaction.Length > CharLimit - 2)
                    throw new ArgumentException("Transaction length exceeds limit", nameof(transaction));

                bool result;

                // the length of this transaction plus all previous transactions must be less than the limit less the # transactions -1 (for commas) less 2 (for square brackets)
                //[{value},{value}]
                if (_transactionLength + transaction.Length <= CharLimit - _transactions.Count - 1 - 2)
                {
                    _transactions.Add(transaction);
                    _transactionLength += transaction.Length;
                    result = true;
                }
                else
                {
                    result = false;
                }

                return result;
            }

            public string AsJson => $"{{\"userId\":\"{_userId}\",\"transactions\":[{string.Join(",", _transactions)}]}}"; // produces {"userId":"<userId>","transactions":[t1,t2,t3]}

            public bool IsEmpty => _transactions.Count == 0;
        }

        [FunctionName("QueueTransactions")]
        public static async Task Run([QueueTrigger(ResourceNames.TransactionFilesQueue, Connection = ResourceNames.StorageConfiguration)]string transactionFileMessage, TraceWriter log)
        {
            log.Info($"Processing transaction file from queue: {transactionFileMessage}");

            var message = JsonConvert.DeserializeObject<TransactionFileMessageValue>(transactionFileMessage);

            using (var stream =
                await AzureBlockBlobHelper.GetReadStream(ResourceNames.TransactionsContainer, message.BlobName))
            {
                using (var reader = new StreamReader(stream))
                {
                    var lineOne = await reader.ReadLineAsync();
                    var lineTwo = await reader.ReadLineAsync();

                    var parser = ParserFactory.GetParser(lineOne, lineTwo);
                    // TODO: Just write this to the poison queue
                    if (parser == null) throw new InvalidOperationException($"Could not find parser for file: {message.BlobName}");

                    // build a series of deduplication messages as a JSON array
                    var transactionList = new TransactionList(message.UserId);

                    // if no header, handle the first line
                    if (!parser.HasHeader)
                    {
                        transactionList.TryAddTransaction(parser.ParseTransaction(lineOne));
                    }

                    // handle the second line
                    if (!transactionList.TryAddTransaction(parser.ParseTransaction(lineTwo)))
                    {
                        throw new InvalidOperationException("The first and/or second transactions exceed the message limit");
                    }

                    while (!reader.EndOfStream)
                    {
                        var line = await reader.ReadLineAsync();
                        if (string.IsNullOrEmpty(line)) continue;   // gracefully handle blank lines; it happens (especially at the end of files)

                        var transaction = parser.ParseTransaction(line);
                        if (!transactionList.TryAddTransaction(transaction))
                        {
                            // post the transactions we have
                            await AzureQueueStorageHelper.QueueMessage(ResourceNames.TransactionRecordsQueue, transactionList.AsJson);

                            // start a new list
                            transactionList = new TransactionList(message.UserId, transaction);
                        }
                    }

                    // post the last set of transactions if there are any
                    if (!transactionList.IsEmpty)
                    {
                        await AzureQueueStorageHelper.QueueMessage(ResourceNames.TransactionRecordsQueue, transactionList.AsJson);
                    }
                }
            }

            log.Info($"Processing message: {transactionFileMessage} complete");
        }
    }
}
