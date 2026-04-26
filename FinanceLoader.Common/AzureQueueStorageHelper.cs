using System;
using System.Collections.Concurrent;
using System.Threading.Tasks;
using Azure.Storage.Queues;

namespace FinanceLoader.Common
{
    public static class AzureQueueStorageHelper
    {
        private static readonly QueueClientOptions ClientOptions =
            new() { MessageEncoding = QueueMessageEncoding.Base64 };

        private static readonly ConcurrentDictionary<string, QueueClient> CreatedQueues = new();

        private static async Task<QueueClient> GetQueue(string name)
        {
            if (string.IsNullOrEmpty(name)) throw new ArgumentNullException(nameof(name));

            if (CreatedQueues.TryGetValue(name, out var cached)) return cached;

            var queue = new QueueClient(
                Environment.GetEnvironmentVariable(ResourceNames.StorageConfiguration),
                name,
                ClientOptions);
            await queue.CreateIfNotExistsAsync();
            CreatedQueues[name] = queue;
            return queue;
        }

        public static async Task QueueMessage(string name, string message)
        {
            if (string.IsNullOrEmpty(message)) throw new ArgumentNullException(nameof(message));

            var queue = await GetQueue(name);
            await queue.SendMessageAsync(message);
        }

        /// <summary>
        /// Converts message to JSON and serializes as a string
        /// </summary>
        public static async Task QueueMessage(string name, object message)
        {
            if (message == null) throw new ArgumentNullException(nameof(message));

            var queue = await GetQueue(name);
            await queue.SendMessageAsync(JsonUtil.ToJsonString(message));
        }
    }
}
