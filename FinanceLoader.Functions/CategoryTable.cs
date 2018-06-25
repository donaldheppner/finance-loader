using Microsoft.WindowsAzure.Storage.Table;

namespace FinanceLoader.Functions
{
    public class CategoryTable : TableEntity
    {
        public CategoryTable(string userId, string name) : base(userId, name) { }

        public string UserId => PartitionKey;
        public string Name => RowKey;
    }
}
