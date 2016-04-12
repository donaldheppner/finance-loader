using FinanceLoader.Core.Entities;

namespace FinanceLoader.Core.Rules
{
    internal interface ITransactionRule
    {
        int Precedence { get; }

        bool IsMatch(int index, Transaction[] data);

        bool Exeucte(int index, Transaction[] data);
    }
}