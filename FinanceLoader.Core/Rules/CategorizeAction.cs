using FinanceLoader.Core.Results;

namespace FinanceLoader.Core.Rules
{
    internal class CategorizeAction : IAction
    {
        private readonly string _category;

        public CategorizeAction(string category)
        {
            _category = category;
        }

        public void ApplyAction(int index, CategorizedAccountData[] data)
        {
            data[index].Category = _category;
        }
    }
}
