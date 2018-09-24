using System;
using System.Globalization;
using FinanceLoader.Common.Values;

namespace FinanceLoader.Common.Parser.Csv
{
    class CapitalOneCreditCardParser : ICsvParser
    {
        public string Source => "CapitalOne CC";
        public bool HasHeader => true;

        public bool MatchFormat(string lineOne, string lineTwo)
        {
            var values = CsvUtil.ParseLine(lineOne);

            bool result;

            // first line: Stage, Transaction Date, Posted Date, Card No., Description, Category, Debit, Credit
            if (lineOne.Length > 0)
            {
                result = values.Length == 8 && values[0].Equals("Stage");
            }
            else result = false;

            return result;
        }

        public TransactionValue ParseTransaction(string line)
        {
            var row = CsvUtil.ParseLine(line);

            var transactionDate = DateTime.ParseExact(row[1], "MM/dd/yyyy", CultureInfo.InvariantCulture);
            var description = row[4];
            var debit = string.IsNullOrEmpty(row[6]) ? (decimal?)null : decimal.Parse(row[6]);
            var credit = string.IsNullOrEmpty(row[7]) ? (decimal?)null : decimal.Parse(row[7]);

            return new TransactionValue
            {
                TransactionDate = ParserUtil.GetDate(transactionDate),
                Description = description,
                Debit = debit,
                Credit = credit,
                Source = Source,
                Raw = line
            };
        }
    }
}
