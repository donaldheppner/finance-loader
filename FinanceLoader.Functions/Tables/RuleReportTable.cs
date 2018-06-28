namespace FinanceLoader.Functions.Tables
{
    /// <summary>
    /// Stores how many times a rule was run for a given report
    /// </summary>
    public class RuleReportTable : AbstractReportTable
    {
        public const string TableName = "RuleReport";

        public RuleReportTable(string userId, string reportId, string ruleId) : base(userId, reportId, ruleId) { }

        public string RuleId => RowKey;

        public int Count { get; set; }
    }
}
