namespace FinanceLoader.Common.Tables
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

        public RuleConflictReportTable(string userId, string transactionId) : base(userId, transactionId)
        {
        }

        public string TransactionId => RowKey;

        public string MatchedRules { get; set; }
    }
}
