using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using FinanceLoader.Core.Entities;

namespace FinanceLoader.Core.Rules
{
    class CheckTransferTransactionRule : ITransactionRule
    {
        public CheckTransferTransactionRule()
        {
            Precedence = 1;
        }

        public int Precedence { get; set; }

        public bool Exeucte(int index, Transaction[] data)
        {
            throw new NotImplementedException();
        }

        public bool IsMatch(int index, Transaction[] data)
        {
            throw new NotImplementedException();
        }
    }
}
