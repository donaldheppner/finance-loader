using FinanceLoader.Functions.Values;
using Microsoft.WindowsAzure.Storage.Table;

namespace FinanceLoader.Functions.Tables
{
    public class CategoryTable : TableEntity
    {
        public const string TableName = "Category";

        public CategoryTable() { }
        public CategoryTable(string userId, string name) : base(userId, name) { }

        public string UserId => PartitionKey;
        public string Name => RowKey;

        internal CategoryValue CreateValue()
        {
            return new CategoryValue { UserId = UserId, Name = Name };
        }
    }
}
