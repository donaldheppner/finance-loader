using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using FinanceLoader.Core.Entities;

namespace FinanceLoader.Core.Parser
{
    public class PncExportParser : IParser
    {
        public string Source => "PNC";

        // sample data
        // Date,Description,Withdrawals,Deposits,Balance
        // "02/19/2016","RECURRING DEBIT CARD  XXXXX6050 TWCTIME WARNER CABLE     XXXXX4638 NC","$109.76","","$553.55"
        public bool MatchFormat(string[][] data)
        {
            bool result;

            if (data.Length > 0)
            {
                result = string.Join(",", data[0]).Equals("Date,Description,Withdrawals,Deposits,Balance");
            }
            else result = false;

            return result;
        }

        public AccountData[] LoadAccountData(string[][] data)
        {
            var result = new List<AccountData>();

            foreach (var row in data.Skip(1))       // skips the header row
            {
                var transactionDate = DateTime.ParseExact(row[0], @"MM/dd/yyyy", CultureInfo.InvariantCulture);
                var description = row[1];

                var debitString = row[2].TrimStart('$');
                var debit = string.IsNullOrEmpty(debitString) ? 0 : decimal.Parse(debitString);

                var creditString = row[3].TrimStart('$');
                var credit = string.IsNullOrEmpty(creditString) ? 0 : decimal.Parse(creditString);

                var balanceString = row[4].TrimStart('$');
                var balance = decimal.Parse(balanceString);

                AccountData dataRow = new AccountData
                {
                    TransactionDate = transactionDate,
                    Debit = debit,
                    Credit = credit,
                    Balance = balance,
                    Description = description,
                    Source = new AccountDataSource {  Source = Source }
                };

                result.Add(dataRow);
            }

            return result.ToArray();
        }
    }
}
