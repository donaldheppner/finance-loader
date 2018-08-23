using System.Threading.Tasks;
using FinanceLoader.Common.Tables;
using Microsoft.WindowsAzure.Storage;
using Microsoft.WindowsAzure.Storage.Table;
using static FinanceLoader.Common.AuthenticationUtil;

namespace FinanceLoader.Common
{
    public class CategoryOperations
    {
        private readonly ILog _log;

        public CategoryOperations(ILog log)
        {
            _log = log;
        }

        /// <summary>
        /// 
        /// </summary>
        /// <param name="oldName"></param>
        /// <param name="newName"></param>
        /// <returns></returns>
        /// <exception cref="StorageException"></exception>
        public async Task UpdateCategory(string oldName, string newName)
        {
            _log.Info($"Updating category: {oldName} to {newName}");

            try
            {
                // delete the old category
                var tableResult = await AzureTableHelper.Delete(CategoryTable.TableName, new CategoryTable(NameIdentifier, oldName));
                _log.Verbose($"Category deleted as part of update: {tableResult.HttpStatusCode}");

                // create a new category
                tableResult = await AzureTableHelper.InsertOrReplace(CategoryTable.TableName, new CategoryTable(NameIdentifier, newName));
                _log.Verbose($"Category created as part of update: {tableResult.HttpStatusCode}");

                // get the rules affected
                var rules = await AzureTableHelper.Query<RuleTable>(RuleTable.TableName,
                    TableQuery.GenerateFilterCondition(AzureTableHelper.PartitionKey, QueryComparisons.Equal, NameIdentifier),
                    TableQuery.GenerateFilterCondition(nameof(RuleTable.Category), QueryComparisons.Equal, oldName));

                foreach (var rule in rules)
                {
                    _log.Verbose($"Updating rule: {rule.RuleId}");
                    rule.Category = newName;
                    tableResult = await AzureTableHelper.Merge(RuleTable.TableName, rule);
                    _log.Verbose($"Updated rule: {rule.RuleId}: ${tableResult.HttpStatusCode}");
                }

                _log.Info($"Updated category: {oldName} to {newName}");
            }
            catch (StorageException storageException)
            {
                _log.Error($"Could not update category: {oldName}, {storageException.Message}", storageException);
                throw;
            }
        }
    }
}
