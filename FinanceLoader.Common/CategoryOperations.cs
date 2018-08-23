using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using FinanceLoader.Common.Tables;
using FinanceLoader.Common.Values;
using Microsoft.WindowsAzure.Storage;
using Microsoft.WindowsAzure.Storage.Table;
using Newtonsoft.Json;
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

        public async Task CreateCategory(string categoryName)
        {
            _log.Info($"Creating category: {categoryName}");

            // insert or replace can be used safely here since the category name is the rowkey
            var tableResult = await AzureTableHelper.InsertOrReplace(CategoryTable.TableName,
                new CategoryTable(NameIdentifier, categoryName));

            _log.Info($"Created category: {categoryName} with status code: {tableResult.HttpStatusCode}");

        }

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

        public async Task ImportCategoryAndRulesFile(Stream file)
        {
            // using hashsets here strips any duplicates from the uploaded set
            // no ID is used to ensure no functional duplication
            // NOTE: if two functionally equiavlent rules are uploaded, one with and ID and one without, it will keep the first one encountered
            var uploadedRules = new HashSet<RuleValue>(new RuleValue.ComparerNoId());
            var uploadedCategories = new HashSet<string>();
            using (var reader = new StreamReader(file))
            using (var jsonReader = new JsonTextReader(reader))
            {
                var serializer = new JsonSerializer();
                var categories = serializer.Deserialize<CategoryValue[]>(jsonReader);
                uploadedRules.UnionWith(categories.SelectMany(c => c.Rules));
                uploadedCategories.UnionWith(categories.Select(c => c.Name));

                _log.Info($"{categories.Length} categories and {uploadedRules.Count} unique rules uploaded");
            }

            // deduplicate and load
            var userConstraint = TableQuery.GenerateFilterCondition(AzureTableHelper.PartitionKey,
                QueryComparisons.Equal, NameIdentifier);

            // start by getting all existing categories
            var categoryRows =
                await AzureTableHelper.Query<CategoryTable>(CategoryTable.TableName, userConstraint);
            var existingCategories = categoryRows.Select(c => c.Name);

            uploadedCategories
                .ExceptWith(existingCategories); // categories are easy, they are just a name, and that name is the key

            if (uploadedCategories.Count > 0)
            {
                var categoryInsertResult = await AzureTableHelper.Insert(CategoryTable.TableName,
                    uploadedCategories.Select(c => new CategoryTable(NameIdentifier, c))
                        .ToList());

                _log.Info($"Inserted {categoryInsertResult.Count} unique categories");
            }
            else
            {
                _log.Info("No unique categories to insert");
            }

            // there are two use-cases for rules: new rules, with no existing ID, and updates to existing rules that have an id
            // also, we don't want to create duplicate rules if someone is loading something with the same criteria but no id
            var ruleRows = await AzureTableHelper.Query<RuleTable>(RuleTable.TableName, userConstraint);
            var existingRules = ruleRows.Select(r => r.ToValue());

            // this gets rid of all rules that are functionally equivalent to an existing rule
            uploadedRules.ExceptWith(existingRules);
            if (uploadedRules.Count > 0)
            {
                var rulesTables = new List<RuleTable>();
                foreach (var rule in uploadedRules)
                {
                    if (string.IsNullOrEmpty(rule.RuleId))
                    {
                        rule.RuleId = AzureTableHelper.NewId;
                    }
                    rulesTables.Add(RuleTable.FromValue(NameIdentifier, rule));
                }

                var rulesInsertResult = await AzureTableHelper.InsertOrMerge(RuleTable.TableName, rulesTables);
                _log.Info($"Inserted/merged {rulesInsertResult.Count} unique rules");
            }
            else
            {
                _log.Info("No unique rules to insert");
            }
        }

        public async Task DeleteCategory(string name)
        {
            _log.Info($"Deleting category: {name}");

            var tableResult = await AzureTableHelper.Delete(CategoryTable.TableName, new CategoryTable(NameIdentifier, name));

            _log.Info($"Deleted category: {name} with status {tableResult.HttpStatusCode}");
        }

        public async Task<CategoryValue> ReadCategory(string name)
        {
            _log.Info($"Reading category with name {name}");

            var category = await AzureTableHelper.Get<CategoryTable>(CategoryTable.TableName, NameIdentifier, name);
            return category.ToValue();
        }

        public async Task<IEnumerable<CategoryValue>> ReadCategories(bool expandRules)
        {
            _log.Info("Reading categories");

            IEnumerable<CategoryValue> result;

            var pkConstraint =
                TableQuery.GenerateFilterCondition(AzureTableHelper.PartitionKey, QueryComparisons.Equal, NameIdentifier);
            var categoryRows = await AzureTableHelper.Query<CategoryTable>(CategoryTable.TableName, pkConstraint);

            if (expandRules)
            {
                _log.Info("Getting all the rules for all the categories");
                var ruleRows = await AzureTableHelper.Query<RuleTable>(RuleTable.TableName, pkConstraint);
                var ruleDictionary = new Dictionary<string, List<RuleValue>>();
                foreach (var rule in ruleRows.Select(r => r.ToValue()))
                {
                    if (ruleDictionary.TryGetValue(rule.Category, out var rules))
                    {
                        rules.Add(rule);
                    }
                    else
                    {
                        ruleDictionary.Add(rule.Category, new List<RuleValue> { rule });
                    }
                }

                result = ruleDictionary.Select(r => new CategoryValue
                {
                    Name = r.Key,
                    Rules = r.Value.ToArray()
                });
            }
            else
            {
                result = categoryRows.Select(c => c.ToValue());
            }

            return result;
        }
    }
}
