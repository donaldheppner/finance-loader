using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Microsoft.WindowsAzure.Storage.Table;

namespace FinanceLoader.Functions.Tables
{
    public abstract class AbstractReportTable : TableEntity
    {
        protected AbstractReportTable() { }

        protected AbstractReportTable(string userId, string reportId, string rowKey) : base(GetPartitionKey(userId, reportId), rowKey) { }

        private static string GetPartitionKey(string userId, string reportId)
        {
            return userId + "-" + reportId;
        }

        public string UserId => PartitionKey.Split('-')[0];
        public string ReportId => PartitionKey.Split('-')[1];
    }
}
