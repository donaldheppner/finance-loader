using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using FinanceLoader.Functions.Values;

namespace FinanceLoader.Functions.Parser
{
    public class LegacyDatabaseParser : IParser
    {
        public string Source => "Database";
        public bool HasHeader => true;

        public bool MatchFormat(string lineOne, string lineTwo)
        {
            return lineOne.Equals("Date,Description,Debit,Credit,Balance,Source,IsDeleted,Category,CategoryOverride,Tags");
        }

        public TransactionValue ParseTransaction(string line)
        {
            var row = CsvUtil.ParseLine(line);

            var transactionDate = DateTime.ParseExact(row[0], "yyyy-MM-dd", CultureInfo.InvariantCulture);
            var description = row[1];
            var debit = decimal.Parse(row[2]);
            var credit = decimal.Parse(row[3]);
            var balance = decimal.Parse(row[4]);
            var source = row[5];

            return new TransactionValue
            {
                TransactionDate = ParserUtil.GetDate(transactionDate),
                Description = description,
                Debit = debit,
                Credit = credit,
                Balance = balance,
                Source = source,
                Raw = line
            };
        }
    }
}
