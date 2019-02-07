using Microsoft.WindowsAzure.Storage.Table;

namespace FinanceLoader.Common.Tables
{
    public abstract class AbstractReportTable : TableEntity
    {
        protected AbstractReportTable() { }

        protected AbstractReportTable(string userId, string rowKey) : base(userId, rowKey) { }
    }
}
