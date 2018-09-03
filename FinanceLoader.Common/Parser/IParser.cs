using FinanceLoader.Common.Values;

namespace FinanceLoader.Common.Parser
{
    public interface IParser
    {
        string Source { get; }
        bool HasHeader { get; }
        bool MatchFormat(string lineOne, string lineTwo);
        TransactionValue ParseTransaction(string line);
    }
}
