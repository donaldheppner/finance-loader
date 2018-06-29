using FinanceLoader.Functions.Values;
using Microsoft.WindowsAzure.Storage.Table;

namespace FinanceLoader.Functions.Tables
{
    class RuleTable : TableEntity
    {
        public const string TableName = "Rule";

        public RuleTable() { }

        public RuleTable(string userId, string ruleId) : base(userId, ruleId) { }

        public string UserId => PartitionKey;
        public string RuleId => RowKey;

        public string Category { get; set; }
        public string Description { get; set; }
        public string NotDescription { get; set; }
        public string Source { get; set; }
        public string Credit { get; set; }
        public string Debit { get; set; }
        public string Balance { get; set; }
        public string Tags { get; set; }
        public int? Precendence { get; set; }

        public RuleValue ToValue()
        {
            return new RuleValue
            {
                RuleId = RuleId,
                Category = Category,
                Description = Description,
                NotDescription = NotDescription,
                Source = Source,
                Credit = JsonUtil.FromJsonString<ValueConstraintValue>(Credit),
                Debit = JsonUtil.FromJsonString<ValueConstraintValue>(Debit),
                Balance = JsonUtil.FromJsonString<ValueConstraintValue>(Balance),
                Tags = string.IsNullOrEmpty(Tags) ? null : JsonUtil.FromJsonString<string[]>(Tags),
                Precendence = Precendence
            };
        }

        public static RuleTable FromValue(string userId, RuleValue value)
        {
            return new RuleTable(userId, value.RuleId)
            {
                Category = value.Category,
                Description = value.Description,
                NotDescription = value.NotDescription,
                Source = value.Source,
                Credit = JsonUtil.ToJsonString(value.Credit),
                Debit = JsonUtil.ToJsonString(value.Debit),
                Balance = JsonUtil.ToJsonString(value.Balance),
                Tags = JsonUtil.ToJsonString(value.Tags),
                Precendence = value.Precendence
            };
        }
    }
}
