namespace FinanceLoader.Common.Rules
{
    public interface ITransactionRule
    {
        string Id { get; }
        int Precedence { get; }
        bool IsMatch(Transaction transaction);
        bool Exeucte(Transaction transaction);
    }
}