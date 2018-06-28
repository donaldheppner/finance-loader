namespace FinanceLoader.Functions.Rules
{
    internal class CategorizeAction : IAction
    {
        private readonly string _category;

        public CategorizeAction(string category)
        {
            _category = category;
        }

        public void ApplyAction(Transaction transaction)
        {
            transaction.Category = _category;
        }
    }
}
