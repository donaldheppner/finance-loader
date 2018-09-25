using System.Collections.Generic;
using System.IO;
using FinanceLoader.Common.Values;

namespace FinanceLoader.Common.Parser
{
    public interface IParser
    {
        IEnumerable<TransactionValue> Parse(Stream data);
        bool IsMatch(string filename);
    }
}
