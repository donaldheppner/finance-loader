using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace FinanceLoader.Core.Rules
{
    class AccountRule
    {
        public string Description { get; set; }
        public string Source { get; set; }
        public ValueRule Debit { get; set; }
        public ValueRule Credit { get; set; }
        public ValueRule Balance { get; set; }
    }
}
