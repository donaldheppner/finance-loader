namespace FinanceLoader.Functions.Rules
{
    public interface IAction
    {
        void ApplyAction(Transaction transaction);
    }
}
