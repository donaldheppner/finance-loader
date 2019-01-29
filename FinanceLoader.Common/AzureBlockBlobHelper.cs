using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using Microsoft.WindowsAzure.Storage;
using Microsoft.WindowsAzure.Storage.Blob;

namespace FinanceLoader.Common
{
    public static class AzureBlockBlobHelper
    {
        private static readonly CloudStorageAccount StorageAccount = CloudStorageAccount.Parse(Environment.GetEnvironmentVariable(ResourceNames.StorageConfiguration));
        private static readonly SortedSet<string> CreatedContainers = new SortedSet<string>();

        private static CloudBlobClient Client => StorageAccount.CreateCloudBlobClient();

        private static async Task<CloudBlobContainer> GetContainer(string name)
        {
            if (string.IsNullOrEmpty(name)) { throw new ArgumentException("name must not be empty", nameof(name)); }

            var result = Client.GetContainerReference(name);
            if (!CreatedContainers.Contains(name))
            {
                if (await result.CreateIfNotExistsAsync())
                {
                    BlobContainerPermissions permissions =
                        new BlobContainerPermissions { PublicAccess = BlobContainerPublicAccessType.Off };
                    await result.SetPermissionsAsync(permissions);
                }
                CreatedContainers.Add(name);
            }

            return result;
        }

        public static async Task<Stream> GetWriteStream(string containerName, string blobName)
        {
            var container = await GetContainer(containerName);
            var blob = container.GetBlockBlobReference(blobName);
            return await blob.OpenWriteAsync();
        }

        public static async Task ReleaseLease(string containerName, string blobName, string leaseId)
        {
            var container = await GetContainer(containerName);
            var blob = container.GetBlockBlobReference(blobName);
            await blob.ReleaseLeaseAsync(new AccessCondition { LeaseId = leaseId });
        }

        public static async Task<Stream> GetReadStream(string containerName, string blobName)
        {
            var container = await GetContainer(containerName);
            var blob = container.GetBlockBlobReference(blobName);
            return await blob.OpenReadAsync();
        }

        public static async Task<string> GetLease(string containerName, string blobName)
        {
            var container = await GetContainer(containerName);
            var blob = container.GetBlockBlobReference(blobName);
            return await blob.AcquireLeaseAsync(TimeSpan.FromMinutes(5));
        }


        public static async Task DownloadToStream(Stream target, string containerName, string blobName)
        {
            var container = await GetContainer(containerName);
            var blob = container.GetBlockBlobReference(blobName);
            await blob.DownloadToStreamAsync(target);
        }
    }
}
