namespace FinanceLoader.Common.Tables
{
    public abstract class AbstractReportTable : AbstractTableEntity
    {
        protected AbstractReportTable() { }

        protected AbstractReportTable(string userId, string rowKey) : base(userId, rowKey) { }
    }
}
