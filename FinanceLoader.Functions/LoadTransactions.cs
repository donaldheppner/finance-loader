using System;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Threading.Tasks;
using FinanceLoader.Functions.Parser;
using FinanceLoader.Functions.Tables;
using FinanceLoader.Functions.Values;
using Microsoft.Azure.WebJobs;
using Microsoft.Azure.WebJobs.Extensions.Http;
using Microsoft.Azure.WebJobs.Host;

namespace FinanceLoader.Functions
{
    public static class LoadTransactions
    {
        [FunctionName("LoadTransactions")]
        public static async Task<HttpResponseMessage> Run([HttpTrigger(AuthorizationLevel.Anonymous, "post", Route = "transaction")]HttpRequestMessage req, TraceWriter log)
        {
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
                    result = null;
                    foreach (var file in provider.Contents)
                    {
                        if (file.Headers.ContentLength > 5 * 1024 * 1024)
                        {
                            result = req.CreateErrorResponse(HttpStatusCode.BadRequest, "File too large");
                            break;
                        }
                        var originalFileName = file.Headers.ContentDisposition.FileName;
                        log.Info($"filename is: {originalFileName}");

                        var stream = await file.ReadAsStreamAsync();
                        var reader = new StreamReader(stream);

                        // read the first two lines
                        var lineOne = await reader.ReadLineAsync();
                        var lineTwo = await reader.ReadLineAsync();

                        // get the parser
                        var parser = ParserFactory.GetParser(lineOne, lineTwo);

                        if (parser != null)
                        {
                            // the file format is supported, write the blob to the transactions collection
                            var blobName = Guid.NewGuid().ToString("N");
                            await WriteBlob(ResourceNames.TransactionsContainer, blobName, lineOne, lineTwo, reader);

                            log.Info(
                                $"Validated transaction blob uploded: {ResourceNames.TransactionsContainer}/{blobName}");

                            // record the blob reference in a table
                            var tableResult = await AzureTableHelper.Insert(TransactionFileTable.TableName,
                                new TransactionFileTable(AuthenticationUtil.NameIdentifier, blobName,
                                    originalFileName));

                            log.Info($"Recorded uploaded transaction file: {tableResult.HttpStatusCode}");

                            // queue a message
                            await AzureQueueStorageHelper.QueueMessage(ResourceNames.TransactionFilesQueue,
                                JsonUtil.ToJsonString(new TransactionFileMessageValue(AuthenticationUtil.NameIdentifier,
                                    blobName)));

                            log.Info($"Queued message to process transaction: {tableResult.HttpStatusCode}");

                            result = req.CreateResponse(HttpStatusCode.Accepted);
                        }
                        else
                        {
                            log.Warning("Format not supported");

                            // the file format is NOT supported, write the blob to the transactionsUnsupported collection
                            var blobName = Guid.NewGuid().ToString("N");
                            await WriteBlob(ResourceNames.TransactionsUnsupportedContainer, blobName, lineOne, lineTwo,
                                reader);

                            log.Info(
                                $"Unsupported transaction blob uploded: {ResourceNames.TransactionsUnsupportedContainer}/{blobName}");

                            // record the blob reference in the unsupported table
                            var tableResult = await AzureTableHelper.Insert(TransactionFileUnsupportedTable.TableName,
                                new TransactionFileTable(AuthenticationUtil.NameIdentifier, blobName,
                                    originalFileName));

                            log.Info($"Recorded uploaded unsupported transaction file: {tableResult.HttpStatusCode}");

                            result = req.CreateErrorResponse(HttpStatusCode.BadRequest, "Format not supported");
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

        private static async Task WriteBlob(string containerName, string blobName, string lineOne, string lineTwo, StreamReader reader)
        {
            using (var blobStream = await AzureBlockBlobHelper.GetWriteStream(containerName, blobName))
            {
                using (var blobStreamStream = new StreamWriter(blobStream))
                {
                    // write the first two lines, earlier read
                    await blobStreamStream.WriteLineAsync(lineOne);
                    await blobStreamStream.WriteLineAsync(lineTwo);
                    while (!reader.EndOfStream)
                    {
                        var line = await reader.ReadLineAsync();
                        await blobStreamStream.WriteLineAsync(line);
                    }

                    await blobStreamStream.FlushAsync();
                }
            }
        }
    }
}
