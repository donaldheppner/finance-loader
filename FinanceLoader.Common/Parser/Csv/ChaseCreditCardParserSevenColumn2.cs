using System;
using System.Globalization;
using System.Linq;
using FinanceLoader.Common.Values;

namespace FinanceLoader.Common.Parser.Csv
{
    class ChaseCreditCardParserSevenColumn2 : ICsvParser
    {
        private const int NumberOfColumns = 7;

        public string Source => "Chase";
        public bool HasHeader => true;

        // first Transaction Date,Post Date,Description,Category,Type,Amount,Memo
        // 11/21/2020,11/23/2020,CARTER'S #956,Shopping,Sale,-46.09,
        // 11/22/2020,11/23/2020,PUBLIX #1466,Groceries,Sale,-41.74,
        // 11/22/2020,11/23/2020,PUBLIX #1466,Groceries,Sale,-1.22,
        // 11/22/2020,11/23/2020,COSTCO WHSE #1206,Shopping,Sale,-76.44,
        public bool MatchFormat(string lineOne, string lineTwo)
        {
            return lineOne == @"Transaction Date,Post Date,Description,Category,Type,Amount,Memo";
        }

        public TransactionValue ParseTransaction(string line)
        {
            var row = CsvUtil.ParseLine(line);

            // There are times when the description contains a comma that is not quote-escaped
            // ... ensure the data is of the appropriate length, aggregate additional columns as description
            if (row.Length > NumberOfColumns)
            {
                row[3] = string.Join(",", row.Skip(2).Take(row.Length - NumberOfColumns - 1));
                row[4] = row[row.Length - NumberOfColumns + 4];
            }

            if (!decimal.TryParse(row[5], out decimal amount))
            {
                throw new FormatException($"Could not parse amount from: {row[5]}");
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
