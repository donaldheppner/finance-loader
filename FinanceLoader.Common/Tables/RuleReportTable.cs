namespace FinanceLoader.Common.Tables
{
    /// <summary>
    /// Stores how many times a rule was run for a given report
    /// </summary>
    public class RuleReportTable : AbstractReportTable
    {
        public const string TableName = "RuleReport";

        public RuleReportTable() { }

        public RuleReportTable(string userId, string ruleId) : base(userId, ruleId) { }

        public string RuleId => RowKey;

        public int Count { get; set; }
    }
}
