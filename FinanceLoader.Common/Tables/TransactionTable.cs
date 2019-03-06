using System.Linq;
using FinanceLoader.Common.Values;
using Microsoft.WindowsAzure.Storage.Table;

namespace FinanceLoader.Common.Tables
{
    /// <summary>
    ///  Used in merging in value changes
    /// </summary>
    public class TransactionOverrideTable : TableEntity
    {
        public const string TableName = "Transaction";

        public TransactionOverrideTable()
        {
        }

        public TransactionOverrideTable(string partitionKey, string rowKey, string categoryOverride, string[] tagsOverride) : base(partitionKey, rowKey)
        {
            CategoryOverride = categoryOverride;
            TagsOverride = tagsOverride == null ? null : JsonUtil.ToJsonString(tagsOverride.Select(t=>t.ToLowerInvariant()));
        }

        public string CategoryOverride { get; set; }
        public string TagsOverride { get; set; }
    }

    public class TransactionTable : TableEntity
    {
        public const string TableName = "Transaction";

        public TransactionTable()
        {
        }

        public TransactionTable(string userId, string transactionId) : base(userId, transactionId) { }

        public string UserId => PartitionKey;
        public string TransactionId => RowKey;

        // date is stored as an int: 20180628
        public int TransactionDate { get; set; }
        public string Description { get; set; }
        public double? Debit { get; set; }
        public double? Credit { get; set; }
        public double? Balance { get; set; }
        public string Source { get; set; }
        public string CategoryOverride { get; set; }
        public string TagsOverride { get; set; }
        public string Raw { get; set; }

        public TransactionValue ToValue()
        {
            return new TransactionValue
            {
                TransactionId = TransactionId,
                TransactionDate = TransactionDate,
                Description = Description,
                Debit = (decimal?)Debit,
                Credit = (decimal?)Credit,
                Balance = (decimal?)Balance,
                Source = Source,
                CategoryOverride = CategoryOverride,
                TagsOverride = TagsOverride == null ? null : JsonUtil.FromJsonString<string[]>(TagsOverride),
                Raw = Raw
            };
        }

        public static TransactionTable FromValue(string userId, TransactionValue value)
        {
            return new TransactionTable(userId, value.TransactionId)
            {
                TransactionDate = value.TransactionDate,
                Description = value.Description,
                Debit = (double?)value.Debit,
                Credit = (double?)value.Credit,
                Balance = (double?)value.Balance,
                Source = value.Source,
                CategoryOverride = value.CategoryOverride,
                TagsOverride = value.TagsOverride == null ? null : JsonUtil.ToJsonString(value.TagsOverride.Select(t=>t.ToLowerInvariant())),
                Raw = value.Raw
            };
        }
    }
}
