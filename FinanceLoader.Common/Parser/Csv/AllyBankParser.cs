using System;
using System.Globalization;
using FinanceLoader.Common.Values;

namespace FinanceLoader.Common.Parser.Csv
{
    /// <summary>
    /// Sample:
    /// Date, Time, Amount, Type, Description
    /// 2019-05-22,05:26:58,9400.00,Deposit,Requested transfer from DONALD HEPPNER Ally Bank Transfer
    /// </summary>
    class AllyBankParser : ICsvParser
    {
        public string Source => "Ally Bank";

        public bool HasHeader => true;

        public bool MatchFormat(string lineOne, string lineTwo)
        {
            return lineOne == "Date, Time, Amount, Type, Description";
        }

        public TransactionValue ParseTransaction(string line)
        {
            // 2019-05-22,05:26:58,9400.00,Deposit,Requested transfer from DONALD HEPPNER Ally Bank Transfer
            var row = CsvUtil.ParseLine(line);

            var transactionDate = DateTime.ParseExact(row[0], "yyyyy-MM-dd", CultureInfo.InvariantCulture);
            var amount = decimal.Parse(row[2]);
            var type = row[3];

            var credit = (type == "Deposit") ? Math.Abs(amount) : (decimal?)null;
            var debit = (type != "Deposit") ? Math.Abs(amount) : (decimal?)null;
            var description = row[4];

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
