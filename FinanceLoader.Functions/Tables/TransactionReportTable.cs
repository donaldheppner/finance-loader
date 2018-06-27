using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace FinanceLoader.Functions.Tables
{
    class TransactionReportTable
    {
        public DateTime TransactionDate { get; set; }
        public string Description { get; set; }
        public decimal Debit { get; set; }
        public decimal Credit { get; set; }
        public decimal Balance { get; set; }
        public string Source { get; set; }
        public string Category { get; set; }
        public string CategoryOverride { get; set; }
        public string Tags { get; set; }
        public string TagsOverride { get; set; }
    }
}
