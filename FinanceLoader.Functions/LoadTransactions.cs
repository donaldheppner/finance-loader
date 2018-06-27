using System;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Threading.Tasks;
using FinanceLoader.Functions.Parser;
using Microsoft.Azure.WebJobs;
using Microsoft.Azure.WebJobs.Extensions.Http;
using Microsoft.Azure.WebJobs.Host;
using Microsoft.WindowsAzure.Storage;
using Microsoft.WindowsAzure.Storage.Blob;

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
                foreach (var file in provider.Contents)
                {
                    var stream = await file.ReadAsStreamAsync();
                    var reader = new StreamReader(stream);

                    // read the first two lines
                    var lineOne = await reader.ReadLineAsync();
                    var lineTwo = await reader.ReadLineAsync();

                    // get the parser
                    var parser = ParserFactory.GetParser(lineOne, lineTwo);

                    if (parser == null)
                    {
                        log.Warning("Format not supported");

                        // TODO: Capture unsupported formats in their own storage blobs
                        result = req.CreateErrorResponse(HttpStatusCode.InternalServerError, "Format not supported");
                    }
                    else
                    {
                        // write the blob
                        var storageAccount =
                            CloudStorageAccount.Parse(Environment.GetEnvironmentVariable("AzureWebJobsStorage"));
                        var blobClient = storageAccount.CreateCloudBlobClient();
                        var container = blobClient.GetContainerReference("transactions");
                        if (await container.CreateIfNotExistsAsync())
                        {
                            var permissions = await container.GetPermissionsAsync();
                            permissions.PublicAccess = BlobContainerPublicAccessType.Off;
                            await container.SetPermissionsAsync(permissions);
                        }

                        var blob = container.GetBlockBlobReference(Guid.NewGuid().ToString("N"));
                        var blobStream = await blob.OpenWriteAsync();
                        var blobStreamStream = new StreamWriter(blobStream);

                        // write the first two lines, earlier read
                        await blobStreamStream.WriteLineAsync(lineOne);
                        await blobStreamStream.WriteLineAsync(lineTwo);
                        while (!reader.EndOfStream)
                        {
                            var line = await reader.ReadLineAsync();
                            await blobStreamStream.WriteLineAsync(line);
                        }

                        // record the blob reference in a table
                        // queue a message
                    }
                }
            }

            return req.CreateResponse(HttpStatusCode.OK);
        }
    }
}
