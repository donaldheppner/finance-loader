using System;
using System.Collections.Generic;
using System.IO;
using FinanceLoader.Common.Parser.Csv;
using FinanceLoader.Common.Values;

namespace FinanceLoader.Common.Parser
{
    class AggregateCsvParser : IParser
    {
        public IEnumerable<TransactionValue> Parse(Stream data)
        {
            using (var reader = new StreamReader(data))
            {
                var lineOne = reader.ReadLine();
                var lineTwo = reader.ReadLine();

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
        }

        public bool IsMatch(string filename)
        {
            return filename.EndsWith(".csv");
        }
    }
}
