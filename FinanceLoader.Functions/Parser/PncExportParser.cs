using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using FinanceLoader.Functions.Values;

namespace FinanceLoader.Functions.Parser
{
    public class PncExportParser : IParser
    {
        public string Source => "PNC";
        public bool HasHeader => true;

        // sample data
        // Date,Description,Withdrawals,Deposits,Balance
        // "02/19/2016","RECURRING DEBIT CARD  XXXXX6050 TWCTIME WARNER CABLE     XXXXX4638 NC","$109.76","","$553.55"
        public bool MatchFormat(string lineOne, string lineTwo)
        {
            return lineOne == "Date,Description,Withdrawals,Deposits,Balance";
        }

        public TransactionValue ParseTransaction(string line)
        {
            var row = CsvUtil.ParseLine(line);
            var transactionDate = DateTime.ParseExact(row[0], @"MM/dd/yyyy", CultureInfo.InvariantCulture);
            var description = row[1];

            var debitString = row[2].TrimStart('$');
            var debit = string.IsNullOrEmpty(debitString) ? (decimal?)null : decimal.Parse(debitString);

            var creditString = row[3].TrimStart('$');
            var credit = string.IsNullOrEmpty(creditString) ? (decimal?)null : decimal.Parse(creditString);

            var balanceString = row[4].TrimStart('$');
            var balance = decimal.Parse(balanceString);

            return new TransactionValue
            {
                TransactionDate = ParserUtil.GetDate(transactionDate),
                Debit = debit,
                Credit = credit,
                Balance = balance,
                Description = description,
                Source = Source,
                Raw = line
            };
        }
    }
}
