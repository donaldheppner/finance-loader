using Microsoft.WindowsAzure.Storage.Table;

namespace FinanceLoader.Functions.Tables
{
    public class TransactionReportTable : AbstractReportTable
    {
        public const string TableName = "TransactionReport";

        public TransactionReportTable() : base() { }
        public TransactionReportTable(string userId, string reportId, string transactionId) : base(userId, reportId, transactionId) { }

        public string TransactionId => RowKey;

        public int TransactionDate { get; set; }
        public string Description { get; set; }
        public decimal Debit { get; set; }
        public decimal Credit { get; set; }
        public decimal Balance { get; set; }
        public string Source { get; set; }
        public string Category { get; set; }
        public string CategoryOverride { get; set; }
        public string Tags { get; set; }
        public string TagsOverride { get; set; }
        public string RuleId { get; set; }
    }
}
