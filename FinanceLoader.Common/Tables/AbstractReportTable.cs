using Microsoft.WindowsAzure.Storage.Table;

namespace FinanceLoader.Common.Tables
{
    public abstract class AbstractReportTable : TableEntity
    {
        protected AbstractReportTable() { }

        protected AbstractReportTable(string userId, string reportId, string rowKey) : base((string) GetPartitionKey(userId, reportId), rowKey) { }

        public static string GetPartitionKey(string userId, string reportId)
        {
            return userId + "-" + reportId;
        }

        public string UserId => PartitionKey.Split('-')[0];
        public string ReportId => PartitionKey.Split('-')[1];
    }
}
