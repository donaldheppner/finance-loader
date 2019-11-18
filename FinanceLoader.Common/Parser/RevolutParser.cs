using System;
using System.Collections.Generic;
using System.IO;
using FinanceLoader.Common.Values;

namespace FinanceLoader.Common.Parser
{
    class RevolutParser : IParser
    {
        private bool MatchFormat(string lineOne)
        {
            return lineOne.Equals("Completed Date ; Description ; Paid Out (USD) ; Paid In (USD) ; Exchange Out; Exchange In; Balance (USD); Category; Notes");
        }

        private IEnumerable<TransactionValue> Parse(StreamReader reader, string lineOne)
        {
            // ignore lineOne, the header line

            while (!reader.EndOfStream) {
                // row: Oct 23, 2019 ; Sbb Cff Ffs Mobile Tic FX Rate US$1 = Fr0.9882 ; 56.67 ;  ;  CHF 56.00 ;  ; 27.66; transport; 
                var line = reader.ReadLine();
                if (string.IsNullOrEmpty(line))
                {
                    continue;   // gracefully handle blank lines; it happens (especially at the end of files)
                }

                var row = line.Split(';');
                var transactionDate = ParserUtil.GetDate(DateTime.ParseExact(row[1], @"MM/dd/yyyy", CultureInfo.InvariantCulture))
            }

            

            // header: Completed Date ; Description ; Paid Out (USD) ; Paid In (USD) ; Exchange Out; Exchange In; Balance (USD); Category; Notes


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
            // header: Completed Date ; Description ; Paid Out (USD) ; Paid In (USD) ; Exchange Out; Exchange In; Balance (USD); Category; Notes
            // row: Oct 23, 2019 ; Sbb Cff Ffs Mobile Tic FX Rate US$1 = Fr0.9882 ; 56.67 ;  ;  CHF 56.00 ;  ; 27.66; transport; 

            throw new NotImplementedException();
        }
    }
}
