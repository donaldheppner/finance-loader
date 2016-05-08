using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using FinanceLoader.Core.Entities;

namespace FinanceLoader.Core.Parser
{
    class CapitalOneCreditCardParser : IParser
    {
        public string Source => "CapitalOne CC";

        public bool MatchFormat(string[][] data)
        {
            bool result;

            // first line: Stage, Transaction Date, Posted Date, Card No., Description, Category, Debit, Credit
            if (data.Length > 0)
            {
                var header = data[0];
                result = header.Length == 8 && header[0].Equals("Stage");
            }
            else result = false;

            return result;
        }

        public Transaction[] LoadAccountData(string[][] data)
        {
            var result = new List<Transaction>(data.Length - 1);
            var source = new Source { Name = Source };
            for (int i = 1; i < data.Length; i++)
            {
                var row = data[i];
                var transactionDate = DateTime.ParseExact(row[1], "MM/dd/yyyy", CultureInfo.InvariantCulture);
                var description = row[4];
                var debit = string.IsNullOrEmpty(row[6]) ? 0 : decimal.Parse(row[6]);
                var credit = string.IsNullOrEmpty(row[7]) ? 0 : decimal.Parse(row[7]);

                var transaction = new Transaction
                {
                    TransactionDate = transactionDate,
                    Description = description,
                    Debit = debit,
                    Credit = credit,
                    Source = source
                };

                result.Add(transaction);
            }

            return result.ToArray();
        }
    }
}
