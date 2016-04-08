using FinanceLoader.Core.Results;

namespace FinanceLoader.Core.Rules
{
    internal interface IAccountRule
    {
        int Precedence { get; }

        bool IsMatch(int index, CategorizedAccountData[] data);

        bool Exeucte(int index, CategorizedAccountData[] data);
    }
}