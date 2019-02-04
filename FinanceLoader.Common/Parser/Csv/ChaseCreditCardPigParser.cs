using System;
using System.Globalization;
using System.Linq;
using FinanceLoader.Common.Values;

namespace FinanceLoader.Common.Parser.Csv
{
    // chase credit card parser for year of the pig
    class ChaseCreditCardPigParser : ICsvParser
    {
        private const int NumberOfColumns = 6;

        public string Source => "Chase";
        public bool HasHeader => true;

        // first line: Type,Trans Date,Post Date,Description,Amount
        // Sale,12/06/2016,12/06/2016,UBER   *US DEC05 2YK4W,-5.80
        // Adjustment,11/29/2016,11/29/2016,REDEMPTION CREDIT,212.18
        // Payment,11/11/2016,11/11/2016,Payment Thank You - Web,851.83
        // Type,Trans Date,Post Date,Description,Amount
        public bool MatchFormat(string lineOne, string lineTwo)
        {
            return lineOne == @"Transaction Date,Post Date,Description,Category,Type,Amount";
            //                  0                1         2           3        4    5
        }

        public TransactionValue ParseTransaction(string line)
        {
            var row = CsvUtil.ParseLine(line);

            // There are times when the description contains a comma that is not quote-escaped
            // ... ensure the data is of the appropriate length, aggregate additional columns as description
            if (row.Length > NumberOfColumns)
            {
                row[2] = string.Join(",", row.Skip(3).Take(row.Length - NumberOfColumns - 1));
            }

            if (!decimal.TryParse(row[row.Length - 1], out decimal amount))
            {
                throw new FormatException($"Could not parse amount from: {row[row.Length - 1]}");
            }

            return new TransactionValue
            {
                TransactionDate = ParserUtil.GetDate(DateTime.ParseExact(row[0], @"MM/dd/yyyy", CultureInfo.InvariantCulture)),
                Description = row[2],
                Debit = amount < 0 ? (decimal?)-amount : null,
                Credit = amount >= 0 ? (decimal?)amount : null,
                Source = Source,
                Raw = line
            };
        }
    }
}
