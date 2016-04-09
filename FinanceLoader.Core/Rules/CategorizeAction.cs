using FinanceLoader.Core.Entities;

namespace FinanceLoader.Core.Rules
{
    internal class CategorizeAction : IAction
    {
        private readonly string _category;

        public CategorizeAction(string category)
        {
            _category = category;
        }

        public void ApplyAction(int index, AccountData[] data)
        {
            data[index].Category = _category;
        }
    }
}
