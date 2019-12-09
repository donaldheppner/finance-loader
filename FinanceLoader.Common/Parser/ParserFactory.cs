using FinanceLoader.Common.Values;
using System;
using System.Collections.Generic;
using System.IO;

namespace FinanceLoader.Common.Parser
{
    internal static class ParserFactory
    {
        private static readonly IParser[] Parsers =
        {
            new AggregateCsvParser(),
            new TransactionParser(),
            new RevolutParser()
        };

        /// <summary>
        /// Tries to parse a stream using any available parser
        /// </summary>
        /// <param name="data">A stream that supports setting position to 0</param>
        public static bool TryParse(Stream data, out IEnumerable<TransactionValue> transactions)
        {
            var result = false;
            transactions = null;

            foreach (var source in Parsers)
            {
                data.Position = 0;
                if (source.TryParse(data, out var t))
                {
                    // since we are trying to parse with all the available parsers, declaring t instead of assigning
                    // ... transactions directly keeps transactions from being overwritten if the parsing attempt fails
                    if (result)
                    {
                        throw new Exception("Data matches multiple parsers");
                    }

                    transactions = t;
                    result = true;
                }
            }

            return result;
        }
    }
}
