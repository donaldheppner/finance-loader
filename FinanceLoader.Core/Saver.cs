using System.IO;
using System.Linq;
using FinanceLoader.Core.Entities;

namespace FinanceLoader.Core
{
    public class Saver
    {
        private static string WrapAndEscape(string value)
        {
            value = value.Replace("\"", "\"\"");
            //if (value.Contains("\"") || value.Contains(","))
                value = $"\"{value}\"";

            return value;
        }

        public void Save(Transaction[] transactions, TextWriter writer)
        {
            // write header
            writer.WriteLine("Date,Description,Debit,Credit,Balance,Source,IsDeleted,Category,CategoryOverride,Tags");

            foreach (var transaction in transactions)
            {
                writer.WriteLine("{0:yyyy-MM-dd},{1},{2:N2},{3:N2},{4:N2},{5},{6},{7},{8},{9}",
                    transaction.TransactionDate,
                    WrapAndEscape(transaction.Description),
                    transaction.Debit,
                    transaction.Credit,
                    transaction.Balance,
                    transaction.Source,
                    transaction.IsDeleted,
                    transaction.Category != null ? transaction.Category.Name : string.Empty,
                    transaction.CategoryOverride != null ? transaction.CategoryOverride.Name : string.Empty,
                    transaction.Tags != null && transaction.Tags.Count > 0
                        ? WrapAndEscape(string.Join(",", transaction.Tags.Select(t => t.Name).ToArray())) : string.Empty);
            }
        }
    }
}
