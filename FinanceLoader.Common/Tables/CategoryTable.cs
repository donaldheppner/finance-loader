using FinanceLoader.Common.Values;
using Microsoft.WindowsAzure.Storage.Table;

namespace FinanceLoader.Common.Tables
{
    public class CategoryTable : TableEntity
    {
        public const string TableName = "Category";

        public CategoryTable() { }
        public CategoryTable(string userId, string name) : base(userId, name) { }

        public string UserId => PartitionKey;
        public string Name => RowKey;

        public CategoryValue ToValue()
        {
            return new CategoryValue { Name = Name };
        }
    }
}
