using System.Collections.Generic;
using System.IO;
using FinanceLoader.Common.Values;

namespace FinanceLoader.Common.Parser
{
    public interface IParser
    {
        bool TryParse(Stream data, out IEnumerable<TransactionValue> transactions);
        bool IsMatch(string filename);
    }
}
