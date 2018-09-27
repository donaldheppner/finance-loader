using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using FinanceLoader.Common.Values;

namespace FinanceLoader.Common.Parser.Pdf
{
    public interface IPdfParser
    {
        bool MatchFormat(string documentText);
        IEnumerable<TransactionValue> ParseTransactions(string documentText);
    }
}
