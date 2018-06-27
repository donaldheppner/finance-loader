using FinanceLoader.Functions.Values;

namespace FinanceLoader.Functions.Parser
{
    public interface IParser
    {
        string Source { get; }
        bool HasHeader { get; }
        bool MatchFormat(string lineOne, string lineTwo);
        TransactionValue ParseTransaction(string line);
    }
}
