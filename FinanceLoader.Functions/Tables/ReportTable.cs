using Microsoft.WindowsAzure.Storage.Table;

namespace FinanceLoader.Functions.Tables
{
    /// <summary>
    /// A report lookup table, associates report ID with a user
    /// </summary>
    public class ReportTable : TableEntity
    {
        public const string TableName = "report";

        public ReportTable()
        {
        }

        public ReportTable(string userId, string reportId) : base(userId, reportId)
        {
        }

        public string UserId => PartitionKey;
        public string ReportId => RowKey;
    }
}
