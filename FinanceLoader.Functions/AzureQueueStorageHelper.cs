using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using Microsoft.WindowsAzure.Storage;
using Microsoft.WindowsAzure.Storage.Queue;
using Newtonsoft.Json;

namespace FinanceLoader.Functions
{
    public class AzureQueueStorageHelper
    {
        private static readonly CloudStorageAccount StorageAccount = CloudStorageAccount.Parse(Environment.GetEnvironmentVariable(ResourceNames.StorageConfiguration));
        private static readonly SortedSet<string> CreatedQueues = new SortedSet<string>();

        private static CloudQueueClient Client => StorageAccount.CreateCloudQueueClient();

        private static async Task<CloudQueue> GetQueue(string name)
        {
            var queue = Client.GetQueueReference(name);

            if (!CreatedQueues.Contains(name))
            {
                await queue.CreateIfNotExistsAsync();
                CreatedQueues.Add(name);
            }

            return queue;
        }

        public static async Task QueueMessage(string name, string message)
        {
            if (string.IsNullOrEmpty(name)) throw new ArgumentNullException(nameof(name));
            if (string.IsNullOrEmpty(message)) throw new ArgumentNullException(nameof(message));

            var queue = await GetQueue(name);
            await queue.AddMessageAsync(new CloudQueueMessage(message));
        }

        /// <summary>
        /// Converts message to JSON and serializes as a string
        /// </summary>
        public static async Task QueueMessage(string name, object message)
        {
            if (message == null) throw new ArgumentNullException(nameof(message));

            var queue = await GetQueue(name);
            await queue.AddMessageAsync(new CloudQueueMessage(JsonConvert.SerializeObject(message)));
        }
    }
}
