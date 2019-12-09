using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using FinanceLoader.Common.Values;

namespace FinanceLoader.Common.Parser
{
    internal class RevolutParser : IParser
    {
        private const string Source = "Revolut";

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

                var row = line.Split(';').Select(_ => _.Trim()).ToArray();
                var transaction = new TransactionValue()
                {
                    TransactionDate = ParserUtil.GetDate(DateTime.ParseExact(row[0], @"MMM dd, yyyy", CultureInfo.InvariantCulture)),
                    Source = Source,
                    Description = row[1],
                    Debit = string.IsNullOrEmpty(row[2]) ? (decimal?)null : decimal.Parse(row[2]),
                    Credit = string.IsNullOrEmpty(row[3]) ? (decimal?)null : decimal.Parse(row[3]),
                    Balance = decimal.Parse(row[6]),
                    Raw = line
                };

                yield return transaction;
            }
        }

        public bool TryParse(Stream data, out IEnumerable<TransactionValue> transactions)
        {
            // header: Completed Date ; Description ; Paid Out (USD) ; Paid In (USD) ; Exchange Out; Exchange In; Balance (USD); Category; Notes
            // row: Oct 23, 2019 ; Sbb Cff Ffs Mobile Tic FX Rate US$1 = Fr0.9882 ; 56.67 ;  ;  CHF 56.00 ;  ; 27.66; transport; 
            var reader = new StreamReader(data);
            var lineOne = reader.ReadLine();

            if(MatchFormat(lineOne))
            {
                transactions = Parse(reader, lineOne);
                return true;
            }
            else
            {
                transactions = null;
                return false;
            }
        }
    }
}
