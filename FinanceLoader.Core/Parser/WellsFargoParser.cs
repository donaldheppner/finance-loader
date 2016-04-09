using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.RegularExpressions;
using FinanceLoader.Core.Entities;

namespace FinanceLoader.Core.Parser
{
    public class WellsFargoParser : IParser
    {
        public string Source => "Wells Fargo";

        // data sample
        // "04/01/2016","-1.00","*","","SAVE AS YOU GO TRANSFER DEBIT TO XXXXXXXXXXX5542"
        public bool MatchFormat(string[][] data)
        {
            bool result;

            if (data.Length > 0)
            {
                result =
                    data[0].Length == 5 &&
                    Regex.IsMatch(data[0][0], @"\d{2}/\d{2}/\d{4}") &&  // first element is a date
                    Regex.IsMatch(data[0][1], @"-?\d*\.\d{2}");         // second is an amount
            }
            else result = false;

            return result;
        }

        public AccountData[] LoadAccountData(string[][] data)
        {
            var result = new List<AccountData>();

            foreach (var row in data)
            {
                if (row.Length == 0) continue;
                var transactionDate = DateTime.ParseExact(row[0], @"MM/dd/yyyy", CultureInfo.InvariantCulture);
                var amount = decimal.Parse(row[1]);
                var description = row[4];

                AccountData dataRow = new AccountData
                {
                    TransactionDate = transactionDate,
                    Debit = amount < 0 ? amount : 0,
                    Credit = amount >= 0 ? amount : 0,
                    Balance = 0,
                    Description = description,
                    Source = new AccountSource { Source = Source }
                };

                result.Add(dataRow);
            }

            return result.ToArray();
        }
    }
}
