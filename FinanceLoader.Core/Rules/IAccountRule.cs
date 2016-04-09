using FinanceLoader.Core.Entities;

namespace FinanceLoader.Core.Rules
{
    internal interface IAccountRule
    {
        int Precedence { get; }

        bool IsMatch(int index, AccountData[] data);

        bool Exeucte(int index, AccountData[] data);
    }
}