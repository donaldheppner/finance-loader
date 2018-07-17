namespace FinanceLoader.Functions.Tables
{
    /// <summary>
    /// Stores rules that ran against multiple transactions and the transactions they matched
    /// </summary>
    public class RuleConflictReportTable : AbstractReportTable
    {
        public const string TableName = "RuleConflictReport";

        public RuleConflictReportTable()
        {
        }

        public RuleConflictReportTable(string userId, string reportId, string transactionId) : base(userId, reportId, transactionId)
        {
        }

        public string TransactionId => RowKey;

        public string MatchedRules { get; set; }
    }
}
