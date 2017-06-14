using System;
using System.CodeDom;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using FinanceLoader.Core.Entities;

namespace FinanceLoader.Core.Parser
{
    class ChaseCreditCardParser : IParser
    {
        public string Source => "Chase";

        // first line: Type,Trans Date,Post Date,Description,Amount
        // Sale,12/06/2016,12/06/2016,UBER   *US DEC05 2YK4W,-5.80
        // Adjustment,11/29/2016,11/29/2016,REDEMPTION CREDIT,212.18
        // Payment,11/11/2016,11/11/2016,Payment Thank You - Web,851.83
        // Type,Trans Date,Post Date,Description,Amount
        public bool MatchFormat(string[][] data)
        {
            return data.Length > 0 &&
                (string.Join(",", data[0]) == @"Type,Trans Date,Post Date,Description,Amount,Category,Memo" ||
                string.Join(",", data[0]) == @"Type,Trans Date,Post Date,Description,Amount");
        }

        public Transaction[] LoadAccountData(string[][] data)
        {
            var headerLength = data[0].Length;

            var result = new List<Transaction>();
            var source = new Source { Name = Source };

            for (int i = 1; i < data.Length; i++)
            {
                var row = data[i];

                // There are times when the description contains a comma that is not quote-escaped
                // ... ensure the data is of the appropriate length, aggregate additional columns as description
                if (row.Length > headerLength)
                {
                    row[3] = string.Join(",", row.Skip(3).Take(row.Length - headerLength - 1));
                    row[4] = row[row.Length - headerLength + 4];
                }

                if (!decimal.TryParse(row[4], out decimal amount))
                {
                    throw new FormatException($"Could not parse amount from: {row[4]}");
                }

                var transaction = new Transaction
                {
                    TransactionDate = DateTime.ParseExact(row[1], @"MM/dd/yyyy", CultureInfo.InvariantCulture),
                    Description = row[3],
                    Debit = amount < 0 ? -amount : 0,
                    Credit = amount >= 0 ? amount : 0,
                    Source = source
                };

                result.Add(transaction);
            }

            return result.ToArray();
        }
    }
}
