using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using FinanceLoader.Core.Entities;

namespace FinanceLoader.Core
{
    /// <summary>
    /// Utility functions for working with the database file (a CSV)
    /// </summary>
    public static class Database
    {
        private static string WrapAndEscape(string value)
        {
            value = value.Replace("\"", "\"\"");
            if (value.Contains("\"") || value.Contains(","))
            {
                value = $"\"{value}\"";
            }

            return value;
        }

        public static void Save(Transaction[] transactions, Stream stream)
        {
            using (var writer = new StreamWriter(stream))
            {
                Save(transactions, writer);
            }
        }

        public static void Save(Transaction[] transactions, TextWriter writer)
        {
            // write header
            writer.WriteLine("Date,Description,Debit,Credit,Balance,Source,IsDeleted,Category,CategoryOverride,Tags");

            foreach (var transaction in transactions)
            {
                writer.WriteLine("{0:yyyy-MM-dd},{1},{2:F2},{3:F2},{4:F2},{5},{6},{7},{8},{9}",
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

        public static async Task<Transaction[]> Load(Stream databaseStream)
        {
            var streamData = await CsvUtil.ReadData(databaseStream);

            // skip header
            var result = new List<Transaction>(streamData.Length - 1);
            for (int i = 1; i < streamData.Length; i++)
            {
                var row = streamData[i];
                // "Date,Description,Debit,Credit,Balance,Source,IsDeleted,Category,CategoryOverride,Tags"

                var transaction = new Transaction
                {
                    TransactionDate = DateTime.ParseExact(row[0], "yyyy-MM-dd", CultureInfo.InvariantCulture),
                    Description = row[1],
                    Debit = string.IsNullOrEmpty(row[2]) ? 0 : Math.Abs(decimal.Parse(row[2])),
                    Credit = string.IsNullOrEmpty(row[3]) ? 0 : Math.Abs(decimal.Parse(row[3])),
                    Balance = string.IsNullOrEmpty(row[4]) ? 0 : decimal.Parse(row[4]),
                    Source = new Source { Name = row[5] },
                    IsDeleted = bool.Parse(row[6]),
                    Category = new Category { Name = row[7] },
                    CategoryOverride = new Category { Name = row[8] },
                    Tags = string.IsNullOrEmpty(row[9]) ? new List<Tag>() : row[9].Split(',').Select(t => new Tag { Name = t }).ToList()
                };

                result.Add(transaction);
            }

            return result.ToArray();
        }

        /// <summary>
        /// Prunes duplicate transactions
        /// </summary>
        public static Tuple<List<Transaction>, List<Transaction>> RemoveDuplicates(IEnumerable<Transaction> transactions)
        {
            var prunedTransactions = new List<Transaction>();
            var duplicateTransactions = new List<Transaction>();

            foreach (var transaction in transactions)
            {
                if (!prunedTransactions.Contains(transaction, new Transaction.DuplicateComparer()))
                {
                    prunedTransactions.Add(transaction);
                }
                else
                {
                    duplicateTransactions.Add(transaction);
                }
            }

            return new Tuple<List<Transaction>, List<Transaction>>(prunedTransactions, duplicateTransactions);
        }

        /// <summary>
        /// Prunes duplicate tags
        /// </summary>
        public static void RemoveDuplicateTags(Transaction transaction)
        {
            if (transaction.Tags.Count > 1)
            {
                var tags = new List<Tag>();
                foreach (var tag in transaction.Tags)
                {
                    if (!tags.Contains(tag, new Tag.DuplicateComparer()))
                    {
                        tags.Add(tag);
                    }
                }

                if (tags.Count > 0)
                {
                    transaction.Tags = tags;
                }
            }
        }
    }
}
