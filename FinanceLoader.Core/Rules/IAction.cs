using FinanceLoader.Core.Entities;

namespace FinanceLoader.Core.Rules
{
    interface IAction
    {
        void ApplyAction(int index, Transaction[] data);
    }
}
