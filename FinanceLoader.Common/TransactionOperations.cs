using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace FinanceLoader.Common
{
    public class TransactionOperations
    {
        private readonly ILog _log;

        public TransactionOperations(ILog log)
        {
            _log = log;
        }
    }
}
