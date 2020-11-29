using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using FinanceLoader.Common.Values;

namespace FinanceLoader.Common.Parser.Csv
{
    internal class AmericanExpressParser : ICsvParser
    {
        //11/20/2019  Wed,,"COURTYARD 1ZS - GERMANTOWN, TN","Donald Heppner","XXXX-XXXXXX-61004",,,202.38,,,,,,,,
        //11/20/2019  Wed,,"HARTSFIELD ATL ARP PANDA 1248 - ATLANTA, GA","Donald Heppner","XXXX-XXXXXX-61004",,,8.96,,,,,,,,
        //11/15/2019  Fri,,"KEY BRIDGE - ARLINGTON, VA","Donald Heppner","XXXX-XXXXXX-61004",,,265.01,,,,,,,,
        //11/14/2019  Thu,,"GOOD STUFF BURGERS 650000009399232 - ARLINGTON, VA","Donald Heppner","XXXX-XXXXXX-61004",,,15.24,,,,,,,,
        //11/13/2019  Wed,,"VANTAGE PT REST ROSSLYN - ARLINGTON, VA","Donald Heppner","XXXX-XXXXXX-61004",,,15.20,,,,,,,,

        public string Source => "American Express";

        public bool HasHeader => false;

        public bool MatchFormat(string lineOne, string lineTwo)
        {
            var line = CsvUtil.ParseLine(lineOne);
            return line.Length == 16;
        }

        public TransactionValue ParseTransaction(string line)
        {
            // 11/20/2019  Wed,,"COURTYARD 1ZS - GERMANTOWN, TN","Donald Heppner","XXXX-XXXXXX-61004",,,202.38,,,,,,,,
            var row = CsvUtil.ParseLine(line);

            var transactionDate = ParserUtil.GetDate(DateTime.ParseExact(row[0].Substring(0, 10), "MM/dd/yyyy", CultureInfo.InvariantCulture));
            var amount = decimal.Parse(row[7]);

            var debit = amount >= 0 ? amount : (decimal?)null;
            var credit = amount < 0 ? Math.Abs(amount) : (decimal?)null;

            return new TransactionValue
            {
                TransactionDate = transactionDate,
                Description = row[2],
                Debit = debit,
                Credit = credit,
                Source = Source,
                Raw = line
            };
        }
    }
}
