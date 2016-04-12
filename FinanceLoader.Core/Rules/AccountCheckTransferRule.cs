using System;
using FinanceLoader.Core.Entities;

namespace FinanceLoader.Core.Rules
{
    internal class CheckTransferTransactionRule : ITransactionRule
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
