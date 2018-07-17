using System;
using FinanceLoader.Functions.Rules;
using FinanceLoader.Functions.Values;

namespace FinanceLoader.Functions.Tables
{
    public class TransactionReportTable : AbstractReportTable
    {
        public const string TableName = "TransactionReport";

        public TransactionReportTable() { }
        public TransactionReportTable(string userId, string reportId, string transactionId) : base(userId, reportId, transactionId) { }

        public string TransactionId => RowKey;

        public int TransactionDate { get; set; }
        public string Description { get; set; }
        public double? Debit { get; set; }
        public double? Credit { get; set; }
        public double? Balance { get; set; }
        public string Source { get; set; }
        public string Category { get; set; }
        public string CategoryOverride { get; set; }
        public string Tags { get; set; }
        public string TagsOverride { get; set; }
        public string MatchedRuleId { get; set; }

        public static TransactionReportTable FromTransaction(string userId, string reportId, Transaction transaction)
        {
            return new TransactionReportTable(userId, reportId, transaction.TransactionId)
            {
                TransactionDate = transaction.TransactionDate,
                Description = transaction.Description,
                Credit = (double?)transaction.Credit,
                Debit = (double?)transaction.Debit,
                Balance = (double?)transaction.Balance,
                Source = transaction.Source,
                Category = transaction.Category,
                CategoryOverride = transaction.CategoryOverride,
                Tags = JsonUtil.ToJsonString(transaction.Tags),
                TagsOverride = JsonUtil.ToJsonString(transaction.TagsOverride),
                MatchedRuleId = transaction.MatchedRule?.Id
            };
        }

        public TransactionReportValue ToValue()
        {
            return new TransactionReportValue
            {
                TransactionId = TransactionId,
                TransactionDate = TransactionDate,
                Description = Description,
                Credit = Credit.Round(2),
                Debit = Debit.Round(2),
                Balance = Balance.Round(2),
                Source = Source,
                Category = Category,
                CategoryOverride = CategoryOverride,
                Tags = JsonUtil.FromJsonString<string[]>(Tags),
                TagsOverride = JsonUtil.FromJsonString<string[]>(TagsOverride),
                MatchedRuleId = MatchedRuleId
            };
        }
    }
}
