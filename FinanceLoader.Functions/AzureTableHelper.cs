using System;
using System.Collections.Generic;
using System.Text;
using System.Threading.Tasks;
using Microsoft.WindowsAzure.Storage;
using Microsoft.WindowsAzure.Storage.Table;

namespace FinanceLoader.Functions
{
    internal static class AzureTableHelper
    {
        public const string PartitionKey = "PartitionKey";
        public const string RowKey = "RowKey";


        private static readonly CloudStorageAccount StorageAccount = CloudStorageAccount.Parse(Environment.GetEnvironmentVariable("AzureWebJobsStorage"));

        private static readonly SortedSet<string> CreatedTables = new SortedSet<string>();
        
        public static string EncodeString(string toEncode)
        {
            return Convert.ToBase64String(Encoding.UTF8.GetBytes(toEncode));
        }

        public static string DecodeString(string toDecode)
        {
            return Encoding.UTF8.GetString(Convert.FromBase64String(toDecode));
        }

        public static CloudTableClient GetClient()
        {
            return GetClient(StorageAccount);
        }

        private static CloudTableClient GetClient(CloudStorageAccount storageAccount)
        {
            return storageAccount.CreateCloudTableClient();
        }

        public static CloudTable GetTable(CloudTableClient client, string tableName)
        {
            var result = client.GetTableReference(tableName);

            // avoid calling CreateIfNotExists unnecessarily
            if (!CreatedTables.Contains(tableName))
            {
                result.CreateIfNotExists(null, new OperationContext());
                CreatedTables.Add(tableName);
            }

            return result;
        }

        public static async Task<IEnumerable<T>> Retrieve<T>(CloudTableClient client, string tableName,
            params string[] conditions) where T : class, ITableEntity, new()
        {
            return await Retrieve<T>(client, tableName, (IEnumerable<string>) conditions);
        }

        /// <summary>
        /// Aggregates all the results from a table (using the continuation token) before returning.
        /// 
        /// TODO: Allow implement something that can stream back results?
        /// </summary>
        public static async Task<IEnumerable<T>> Retrieve<T>(CloudTableClient client, string tableName, IEnumerable<string> conditions, string conditionOperator = TableOperators.And) where T : class, ITableEntity, new()
        {
            if(conditions == null) throw new ArgumentNullException(nameof(conditions));
            List<T> result = new List<T>();

            var table = GetTable(client, tableName);

            string aggregatedCondition = null;
            foreach (var condition in conditions)
            {
                aggregatedCondition = aggregatedCondition == null 
                                          ? condition 
                                          : TableQuery.CombineFilters(aggregatedCondition, conditionOperator, condition);
            }

            if(aggregatedCondition == null) throw new ArgumentException("Query must have at least one condition", nameof(conditions));

            var query = new TableQuery<T>().Where(aggregatedCondition);
            TableContinuationToken token = null;

            do
            {
                var queryResult = await table.ExecuteQuerySegmentedAsync(query, token);
                token = queryResult.ContinuationToken;
                result.AddRange(queryResult.Results);
            } while (token != null);

            return result;
        }

        public static async Task<T> Retrieve<T>(CloudTableClient client, string tableName, string partitionKey, string rowKey)  where T : class, ITableEntity
        {
            var table = GetTable(client, tableName);
            var queryResult = await table.ExecuteAsync(TableOperation.Retrieve<T>(partitionKey, rowKey));
            return queryResult.Result as T;
        }

        public static async Task<TableResult> Insert<T>(CloudTableClient client, string tableName, T entity) where T : ITableEntity
        {
            var table = GetTable(client, tableName);
            return await table.ExecuteAsync(TableOperation.Insert(entity));
        }

        public static async Task<TableResult> InsertOrReplace<T>(CloudTableClient client, string tableName, T entity) where T : ITableEntity
        {
            var table = GetTable(client, tableName);
            return await table.ExecuteAsync(TableOperation.InsertOrReplace(entity));
        }

        public static TableResult Replace<T>(CloudTableClient client, string tableName, T entity) where T : ITableEntity
        {
            var table = GetTable(client, tableName);
            return table.Execute(TableOperation.Replace(entity));
        }

        public static async Task<TableResult> Delete<T>(CloudTableClient client, string tableName, T entity) where T : ITableEntity
        {
            var table = GetTable(client, tableName);
            return await table.ExecuteAsync(TableOperation.Delete(entity));
        }
    }
}
