using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using FinanceLoader.Core.Results;

namespace FinanceLoader.Core.Rules
{
    class AccountCheckTransferRule : IAccountRule
    {
        public AccountCheckTransferRule()
        {
            Precedence = 1;
        }

        public int Precedence { get; set; }

        public bool Exeucte(int index, CategorizedAccountData[] data)
        {
            throw new NotImplementedException();
        }

        public bool IsMatch(int index, CategorizedAccountData[] data)
        {
            throw new NotImplementedException();
        }
    }
}
