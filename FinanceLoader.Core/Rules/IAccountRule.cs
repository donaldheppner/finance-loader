using FinanceLoader.Core.Results;

namespace FinanceLoader.Core.Rules
{
    internal interface IAccountRule
    {
        void Exeucte(int index, CategorizedAccountData[] data);
    }
}