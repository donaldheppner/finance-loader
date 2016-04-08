using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.RegularExpressions;
using FinanceLoader.Core.Entities;

namespace FinanceLoader.Core.Parser
{
    // sample data
    // 09/28/2015,COSTCO.COM  *ONLINE      800-955-22,960.74,,2524.36
    public class TdCreditCardParser : IParser
    {
        public string Source => "TD Credit Card";

        public bool MatchFormat(string[][] data)
        {
            bool result;

            if (data.Length > 0)
            {
                result =
                    data[0].Length == 5 &&
                    Regex.IsMatch(data[0][0], @"\d{2}/\d{2}/\d{4}") &&  // first element is a date
                    (Regex.IsMatch(data[0][2], @"-?\d*\.\d{2}") || Regex.IsMatch(data[0][3], @"-?\d*\.\d{2}")) &&       // third or fourth element is an amount
                    Regex.IsMatch(data[0][4], @"-?\d*\.\d{2}");         // fifth is an amount
            }
            else result = false;

            return result;
        }

        public AccountData[] LoadAccountData(string[][] data)
        {
            var result = new List<AccountData>();

            foreach (var row in data) 
            {
                var transactionDate = DateTime.ParseExact(row[0], @"MM/dd/yyyy", CultureInfo.InvariantCulture);
                var description = row[1];
                var debit = string.IsNullOrEmpty(row[2]) ? 0 : decimal.Parse(row[2]);
                var credit = string.IsNullOrEmpty(row[3]) ? 0 : decimal.Parse(row[3]);
                var balance = decimal.Parse(row[4]);

                AccountData dataRow = new AccountData
                {
                    TransactionDate = transactionDate,
                    Debit = debit,
                    Credit = credit,
                    Balance = balance,
                    Description = description,
                    Source = new AccountDataSource { Source = Source }
                };

                result.Add(dataRow);
            }

            return result.ToArray();
        }
    }
}
