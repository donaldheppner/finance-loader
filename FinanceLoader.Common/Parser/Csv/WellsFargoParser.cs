using System;
using System.Globalization;
using System.Text.RegularExpressions;
using FinanceLoader.Common.Values;

namespace FinanceLoader.Common.Parser.Csv
{
    public class WellsFargoParser : ICsvParser
    {
        public string Source => "Wells Fargo";
        public bool HasHeader => false;
        public bool MatchFormat(string lineOne, string lineTwo)
        {
            var data = CsvUtil.ParseLine(lineOne);

            return
                data.Length == 5 &&
                Regex.IsMatch(data[0], @"\d{2}/\d{2}/\d{4}") &&  // first element is a date
                Regex.IsMatch(data[1], @"-?\d*\.\d{2}");         // second is an amount
        }

        public TransactionValue ParseTransaction(string line)
        {
            var row = CsvUtil.ParseLine(line);
            var transactionDate = DateTime.ParseExact(row[0], @"MM/dd/yyyy", CultureInfo.InvariantCulture);
            var amount = decimal.Parse(row[1]);
            var description = row[4];

            return new TransactionValue
            {
                TransactionDate = ParserUtil.GetDate(transactionDate),
                Debit = amount < 0 ? (decimal?)-amount : null,
                Credit = amount >= 0 ? (decimal?)amount : null,
                Balance = 0,
                Description = description,
                Source = Source,
                Raw = line
            };
        }
    }
}
