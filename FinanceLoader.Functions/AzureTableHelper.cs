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
        private static readonly SortedSet<string> CreatedTables = new SortedSet<string>();
        
        public static string EncodeString(string toEncode)
        {
            return Convert.ToBase64String(Encoding.UTF8.GetBytes(toEncode));
        }

        public static string DecodeString(string toDecode)
        {
            return Encoding.UTF8.GetString(Convert.FromBase64String(toDecode));
        }

        public static CloudTableClient GetClient(CloudStorageAccount storageAccount)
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

        public static IEnumerable<T> Retrieve<T>(CloudTableClient client, string tableName, IEnumerable<string> conditions, string conditionOperator = TableOperators.And) where T : class, ITableEntity, new()
        {
            var table = GetTable(client, tableName);

            string aggregatedCondition = null;
            foreach (var condition in conditions)
            {
                aggregatedCondition = aggregatedCondition == null 
                                          ? condition 
                                          : TableQuery.CombineFilters(aggregatedCondition, conditionOperator, condition);
            }

            if(aggregatedCondition == null) throw new ArgumentException("Query must have at least one condition", "conditions");

            var query = new TableQuery<T>().Where(aggregatedCondition);

            return table.ExecuteQuery(query);
        }

        public static T Retrieve<T>(CloudTableClient client, string tableName, string partitionKey, string rowKey)  where T : class, ITableEntity
        {
            var table = GetTable(client, tableName);
            var queryResult = table.Execute(TableOperation.Retrieve<T>(partitionKey, rowKey));
            return queryResult.Result as T;
        }

        public static async Task<TableResult> Insert<T>(CloudTableClient client, string tableName, T entity) where T : ITableEntity
        {
            var table = GetTable(client, tableName);
            return await table.ExecuteAsync(TableOperation.Insert(entity));
        }

        public static TableResult InsertOrReplace<T>(CloudTableClient client, string tableName, T entity) where T : ITableEntity
        {
            var table = GetTable(client, tableName);
            return table.Execute(TableOperation.InsertOrReplace(entity));
        }

        public static TableResult Replace<T>(CloudTableClient client, string tableName, T entity) where T : ITableEntity
        {
            var table = GetTable(client, tableName);
            return table.Execute(TableOperation.Replace(entity));
        }

        public static TableResult Delete<T>(CloudTableClient client, string tableName, T entity) where T : ITableEntity
        {
            var table = GetTable(client, tableName);
            return table.Execute(TableOperation.Delete(entity));
        }
    }
}
