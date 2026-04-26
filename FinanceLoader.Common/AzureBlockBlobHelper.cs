using System;
using System.Collections.Concurrent;
using System.IO;
using System.Threading.Tasks;
using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;

namespace FinanceLoader.Common
{
    public static class AzureBlockBlobHelper
    {
        private static readonly BlobServiceClient ServiceClient =
            new BlobServiceClient(Environment.GetEnvironmentVariable(ResourceNames.StorageConfiguration));

        private static readonly ConcurrentDictionary<string, BlobContainerClient> CreatedContainers = new();

        private static async Task<BlobContainerClient> GetContainer(string name)
        {
            if (string.IsNullOrEmpty(name)) throw new ArgumentException("name must not be empty", nameof(name));

            if (CreatedContainers.TryGetValue(name, out var cached)) return cached;

            var container = ServiceClient.GetBlobContainerClient(name);
            await container.CreateIfNotExistsAsync(PublicAccessType.None);
            CreatedContainers[name] = container;
            return container;
        }

        public static async Task<Stream> GetWriteStream(string containerName, string blobName)
        {
            var container = await GetContainer(containerName);
            var blob = container.GetBlobClient(blobName);
            return await blob.OpenWriteAsync(overwrite: true);
        }

        public static async Task<Stream> GetReadStream(string containerName, string blobName)
        {
            var container = await GetContainer(containerName);
            var blob = container.GetBlobClient(blobName);
            return await blob.OpenReadAsync();
        }

        public static async Task DownloadToStream(Stream target, string containerName, string blobName)
        {
            var container = await GetContainer(containerName);
            var blob = container.GetBlobClient(blobName);
            await blob.DownloadToAsync(target);
        }
    }
}
