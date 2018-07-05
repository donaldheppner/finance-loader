using FinanceLoader.Functions.Rules;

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
        public decimal? Debit { get; set; }
        public decimal? Credit { get; set; }
        public decimal? Balance { get; set; }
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
                Credit = transaction.Credit,
                Debit = transaction.Debit,
                Balance = transaction.Balance,
                Source = transaction.Source,
                Category = transaction.Category,
                CategoryOverride = transaction.CategoryOverride,
                Tags = JsonUtil.ToJsonString(transaction.Tags),
                TagsOverride = JsonUtil.ToJsonString(transaction.TagsOverride),
                MatchedRuleId = transaction.MatchedRule?.Id
            };
        }
    }
}
