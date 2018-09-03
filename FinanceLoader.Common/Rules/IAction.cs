namespace FinanceLoader.Common.Rules
{
    public interface IAction
    {
        void ApplyAction(Transaction transaction);
    }
}
