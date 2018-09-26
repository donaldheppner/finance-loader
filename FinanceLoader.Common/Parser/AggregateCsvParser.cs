using FinanceLoader.Common.Parser.Csv;
using FinanceLoader.Common.Values;
using System;
using System.Collections.Generic;
using System.IO;

namespace FinanceLoader.Common.Parser
{
    class AggregateCsvParser : IParser
    {
        private IEnumerable<TransactionValue> Parse(StreamReader reader, string lineOne, string lineTwo)
        {
            var parser = CsvParserFactory.GetParser(lineOne, lineTwo);
            // TODO: Just write this to the poison queue
            if (parser == null)
            {
                throw new InvalidOperationException("Could not find parser for file");
            }

            // if no header, handle the first line
            if (!parser.HasHeader)
            {
                yield return parser.ParseTransaction(lineOne);
            }

            yield return parser.ParseTransaction(lineTwo);

            while (!reader.EndOfStream)
            {
                var line = reader.ReadLine();
                if (string.IsNullOrEmpty(line))
                {
                    continue;   // gracefully handle blank lines; it happens (especially at the end of files)
                }

                var transaction = parser.ParseTransaction(line);
                yield return transaction;
            }
        }

        public bool TryParse(Stream data, out IEnumerable<TransactionValue> transactions)
        {
            using (var reader = new StreamReader(data))
            {
                var lineOne = reader.ReadLine();
                var lineTwo = reader.ReadLine();

                var parser = CsvParserFactory.GetParser(lineOne, lineTwo);
                // TODO: Just write this to the poison queue
                if (parser == null)
                {
                    transactions = null;
                    return false;
                }

                transactions = Parse(reader, lineOne, lineTwo);

                return true;
            }
        }

        public bool IsMatch(string filename)
        {
            return filename.EndsWith(".csv");
        }
    }
}
