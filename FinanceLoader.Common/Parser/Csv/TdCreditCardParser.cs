using System;
using System.Globalization;
using System.Text.RegularExpressions;
using FinanceLoader.Common.Values;

namespace FinanceLoader.Common.Parser.Csv
{
    // sample data
    // 09/28/2015,COSTCO.COM  *ONLINE      800-955-22,960.74,,2524.36
    public class TdCreditCardParser : ICsvParser
    {
        public string Source => "TD Credit Card";

        public bool HasHeader => false;
        public bool MatchFormat(string lineOne, string lineTwo)
        {
            var line = CsvUtil.ParseLine(lineOne);

            return line.Length == 5 &&
                Regex.IsMatch(line[0], @"\d{2}/\d{2}/\d{4}") &&  // first element is a date
                (Regex.IsMatch(line[2], @"-?\d*\.\d{2}") || Regex.IsMatch(line[3], @"-?\d*\.\d{2}")) &&       // third or fourth element is an amount
                Regex.IsMatch(line[4], @"-?\d*\.\d{2}");         // fifth is an amount
        }

        public TransactionValue ParseTransaction(string line)
        {
            var row = CsvUtil.ParseLine(line);
            var transactionDate = DateTime.ParseExact(row[0], @"MM/dd/yyyy", CultureInfo.InvariantCulture);
            var description = row[1];
            var debit = string.IsNullOrEmpty(row[2]) ? (decimal?)null : decimal.Parse(row[2]);
            var credit = string.IsNullOrEmpty(row[3]) ? (decimal?)null : decimal.Parse(row[3]);
            var balance = decimal.Parse(row[4]);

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
