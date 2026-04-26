using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Azure;
using Azure.Data.Tables;

namespace FinanceLoader.Common
{
    public static class AzureTableHelper
    {
        public const string PartitionKey = nameof(ITableEntity.PartitionKey);
        public const string RowKey = nameof(ITableEntity.RowKey);

        public static class QueryComparisons
        {
            public const string Equal = "eq";
            public const string GreaterThan = "gt";
            public const string GreaterThanOrEqual = "ge";
            public const string LessThan = "lt";
            public const string LessThanOrEqual = "le";
            public const string NotEqual = "ne";
        }

        public static class TableOperators
        {
            public const string And = "and";
            public const string Or = "or";
        }

        public static readonly string[] BuiltInOperators = {
            QueryComparisons.Equal,
            QueryComparisons.GreaterThan,
            QueryComparisons.GreaterThanOrEqual,
            QueryComparisons.LessThan,
            QueryComparisons.LessThanOrEqual,
            QueryComparisons.NotEqual,
        };

        public static class StringComparisons
        {
            public const string StartsWith = "startswith";
            public const string EndsWith = "endswith";
            public const string Contains = "contains";
        }

        public static readonly string[] StringOperators =
        {
            StringComparisons.StartsWith,
            StringComparisons.EndsWith,
            StringComparisons.Contains
        };

        public static readonly string[] Operators = BuiltInOperators.Concat(StringOperators).ToArray();

        private static readonly TableServiceClient ServiceClient =
            new TableServiceClient(Environment.GetEnvironmentVariable(ResourceNames.StorageConfiguration));

        private static readonly ConcurrentDictionary<string, TableClient> CreatedTables = new();

        public static string NewId => Guid.NewGuid().ToString("N");

        public static string EncodeString(string toEncode) =>
            Convert.ToBase64String(Encoding.UTF8.GetBytes(toEncode));

        public static string DecodeString(string toDecode) =>
            Encoding.UTF8.GetString(Convert.FromBase64String(toDecode));

        public static TableServiceClient Client => ServiceClient;

        public static TableClient GetTable(string tableName)
        {
            return CreatedTables.GetOrAdd(tableName, name =>
            {
                var client = ServiceClient.GetTableClient(name);
                client.CreateIfNotExists();
                return client;
            });
        }

        /// <summary>
        /// Generates an OData filter clause: <c>field op 'value'</c>. Single quotes in <paramref name="value"/> are escaped.
        /// </summary>
        public static string GenerateFilterCondition(string field, string op, string value)
        {
            var escaped = value == null ? string.Empty : value.Replace("'", "''");
            return $"{field} {op} '{escaped}'";
        }

        public static string CombineFilters(string a, string op, string b) => $"({a}) {op} ({b})";

        public static string AggregateCondition(string conditionOperator, params string[] conditions) =>
            AggregateCondition(conditionOperator, (IEnumerable<string>)conditions);

        public static string AggregateCondition(string conditionOperator, IEnumerable<string> conditions)
        {
            string result = null;
            foreach (var condition in conditions)
            {
                result = result == null ? condition : CombineFilters(result, conditionOperator, condition);
            }
            return result;
        }

        public static async Task<List<T>> Query<T>(string tableName, params string[] conditions) where T : class, ITableEntity, new() =>
            await Query<T>(tableName, (IEnumerable<string>)conditions);

        /// <summary>
        /// Aggregates all the results from a table before returning.
        /// </summary>
        public static async Task<List<T>> Query<T>(string tableName, IEnumerable<string> conditions, string conditionOperator = TableOperators.And) where T : class, ITableEntity, new()
        {
            if (conditions == null) throw new ArgumentNullException(nameof(conditions));

            var aggregated = AggregateCondition(conditionOperator, conditions);
            if (aggregated == null) throw new ArgumentException("Query must have at least one condition", nameof(conditions));

            var table = GetTable(tableName);
            var result = new List<T>();
            await foreach (var entity in table.QueryAsync<T>(filter: aggregated))
            {
                result.Add(entity);
            }
            return result;
        }

        public static IAsyncEnumerable<T> QueryStream<T>(string tableName, params string[] conditions) where T : class, ITableEntity, new() =>
            QueryStream<T>(tableName, (IEnumerable<string>)conditions);

        public static async IAsyncEnumerable<T> QueryStream<T>(string tableName, IEnumerable<string> conditions,
            string conditionOperator = TableOperators.And,
            [EnumeratorCancellation] CancellationToken cancellationToken = default) where T : class, ITableEntity, new()
        {
            if (conditions == null) throw new ArgumentNullException(nameof(conditions));

            var aggregated = AggregateCondition(conditionOperator, conditions);
            if (aggregated == null) throw new ArgumentException("Query must have at least one condition", nameof(conditions));

            var table = GetTable(tableName);
            await foreach (var entity in table.QueryAsync<T>(filter: aggregated, cancellationToken: cancellationToken))
            {
                yield return entity;
            }
        }

        public static async Task<T> Get<T>(string tableName, string partitionKey, string rowKey) where T : class, ITableEntity
        {
            var table = GetTable(tableName);
            try
            {
                var response = await table.GetEntityAsync<T>(partitionKey, rowKey);
                return response.Value;
            }
            catch (RequestFailedException e) when (e.Status == 404)
            {
                return null;
            }
        }

        public static async Task<Response> Insert<T>(string tableName, T entity) where T : class, ITableEntity =>
            await GetTable(tableName).AddEntityAsync(entity);

        /// <summary>
        /// Inserts entities in batches of 100; all must have the same partition key.
        /// </summary>
        public static Task<List<Response>> Insert<T>(string tableName, List<T> entities) where T : class, ITableEntity =>
            BatchOperation(tableName, entities, TableTransactionActionType.Add);

        /// <summary>
        /// Inserts or merges entities in batches of 100; all must have the same partition key.
        /// </summary>
        public static Task<List<Response>> InsertOrMerge<T>(string tableName, List<T> entities) where T : class, ITableEntity =>
            BatchOperation(tableName, entities, TableTransactionActionType.UpsertMerge);

        /// <summary>
        /// Inserts or replaces entities in batches of 100; all must have the same partition key.
        /// </summary>
        public static Task<List<Response>> InsertOrReplace<T>(string tableName, List<T> entities) where T : class, ITableEntity =>
            BatchOperation(tableName, entities, TableTransactionActionType.UpsertReplace);

        /// <summary>
        /// Deletes entities in batches of 100; all must have the same partition key.
        /// </summary>
        public static Task<List<Response>> Delete<T>(string tableName, List<T> entities) where T : class, ITableEntity =>
            BatchOperation(tableName, entities, TableTransactionActionType.Delete);

        private static async Task<List<Response>> BatchOperation<T>(string tableName, List<T> entities, TableTransactionActionType action) where T : class, ITableEntity
        {
            const int batchSize = 100;
            var results = new List<Response>();
            if (entities.Count == 0) return results;

            // ensure all entities have the same partition key
            var key = entities[0].PartitionKey;
            foreach (var entity in entities)
            {
                if (entity.PartitionKey != key)
                {
                    throw new ArgumentException("Not all entities have the same partition key", nameof(entities));
                }
            }

            var table = GetTable(tableName);

            for (var i = 0; i < entities.Count; i += batchSize)
            {
                var slice = entities.Skip(i).Take(batchSize)
                    .Select(e => new TableTransactionAction(action, e));

                var response = await table.SubmitTransactionAsync(slice);
                results.AddRange(response.Value);
            }

            return results;
        }

        public static async Task<Response> Merge<T>(string tableName, T entity) where T : class, ITableEntity =>
            await GetTable(tableName).UpdateEntityAsync(entity, ETag.All, TableUpdateMode.Merge);

        public static async Task<Response> InsertOrReplace<T>(string tableName, T entity) where T : class, ITableEntity =>
            await GetTable(tableName).UpsertEntityAsync(entity, TableUpdateMode.Replace);

        public static async Task<Response> Replace<T>(string tableName, T entity) where T : class, ITableEntity =>
            await GetTable(tableName).UpdateEntityAsync(entity, ETag.All, TableUpdateMode.Replace);

        public static async Task<Response> Delete<T>(string tableName, T entity) where T : class, ITableEntity =>
            await GetTable(tableName).DeleteEntityAsync(entity.PartitionKey, entity.RowKey, ETag.All);
    }
}
