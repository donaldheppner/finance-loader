using System;
using Azure;
using Azure.Data.Tables;

namespace FinanceLoader.Common.Tables
{
    public abstract class AbstractTableEntity : ITableEntity
    {
        protected AbstractTableEntity() { }

        protected AbstractTableEntity(string partitionKey, string rowKey)
        {
            PartitionKey = partitionKey;
            RowKey = rowKey;
        }

        public string PartitionKey { get; set; }
        public string RowKey { get; set; }
        public DateTimeOffset? Timestamp { get; set; }
        public ETag ETag { get; set; }
    }
}
