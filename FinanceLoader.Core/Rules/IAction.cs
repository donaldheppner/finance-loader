using FinanceLoader.Core.Results;

namespace FinanceLoader.Core.Rules
{
    interface IAction
    {
        void ApplyAction(int index, CategorizedAccountData[] data);
    }
}
