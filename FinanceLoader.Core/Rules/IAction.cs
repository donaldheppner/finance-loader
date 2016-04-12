using FinanceLoader.Core.Entities;

namespace FinanceLoader.Core.Rules
{
    public interface IAction
    {
        void ApplyAction(int index, Transaction[] data);
    }
}
