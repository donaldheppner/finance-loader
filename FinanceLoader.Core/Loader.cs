using System;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using FinanceLoader.Core.Entities;
using FinanceLoader.Core.Parser;

namespace FinanceLoader.Core
{
    /// <summary>
    /// For working with relational data (not currently in use)
    /// </summary>
    public class Loader
    {
        private readonly IParser _parser;

        public Loader(IParser parser)
        {
            _parser = parser;
        }

        internal FinanceLoaderDbContext CreateContext()
        {
            return FinanceLoaderDbContext.Create();
        }

        // PROCESS
        // 1. Load the data
        // 2. Ensure there are no duplicates against source
        // 3. Load the data into SQL
        // 4. Add tags with rules
        public async Task LoadAndInsertData(Stream stream)
        {
            await InsertData(await LoadData(stream));
        }

        public async Task<Transaction[]> LoadData(Stream stream)
        {
            var data = await CsvUtil.ReadData(stream);
            var result = LoadData(data);

            return result;
        }

        public Transaction[] LoadData(string[][] data)
        {
            return _parser.LoadAccountData(data);
        }

        // returns new transactions that don't exist in the collection of previous ones
        public Transaction[] RemoveDuplicates(IEnumerable<Transaction> previousTransactions, Transaction[] newTransactions)
        {
            // assume all data comes from the same source
            string source = newTransactions.First().Source.Name;

            // get the earliest date from the source data
            DateTime earliestDate = newTransactions.Min(d => d.TransactionDate);

            // pull the records for that source who date matches or comes later than the earliest date in the data
            var previousRelevantTransactions =
                previousTransactions.Where(a => a.TransactionDate >= earliestDate && a.Source.Name == source);

            // filter the data (O(n^2))
            return newTransactions.Where(item => !previousRelevantTransactions.Contains(item, new Transaction.DuplicateComparer())).ToArray();
        }

        public Transaction[] RemoveDuplicates(Transaction[] data)
        {
            return RemoveDuplicates(CreateContext().Transactions, data);
        }

        public async Task<int> InsertData(Transaction[] data)
        {
            using (var context = CreateContext())
            {
                ReconcileReferences(data, context);

                // insert
                context.Transactions.AddRange(data);

                return await context.SaveChangesAsync();
            }
        }

        public void ReconcileReferences(Transaction[] data, FinanceLoaderDbContext context = null)
        {
            if (context == null) context = CreateContext();

            // load all the existing categories
            var categorties = context.Categories.ToDictionary(c => c.Name, c => c);

            // associate existing categories
            foreach (var row in data)
            {
                if (row.Category != null)
                {
                    Category category;
                    if (categorties.TryGetValue(row.Category.Name, out category))
                    {
                        row.Category = category;
                    }
                    else
                    {
                        // new category
                        categorties.Add(row.Category.Name, row.Category);
                    }
                }
            }


            // load all the sources
            var sources = context.Sources.ToDictionary(s => s.Name, s => s);

            // associate existing sources
            foreach (var row in data)
            {
                Source source;
                if (sources.TryGetValue(row.Source.Name, out source))
                {
                    row.Source = source;
                }
                else
                {
                    // new source
                    sources.Add(row.Source.Name, row.Source);
                }
            }

            // load all the tags
            var tags = context.Tags.ToDictionary(t => t.Name, t => t);

            // associate existing tags
            foreach (var row in data)
            {
                if (row.Tags.Count > 0)
                {
                    var tagsToInsert = new List<Tag>();
                    foreach (var tag in row.Tags)
                    {
                        Tag tagToInsert;
                        if (!tags.TryGetValue(tag.Name, out tagToInsert))
                        {
                            tagToInsert = tag; // this will create a new tag
                            tags.Add(tag.Name, tag); // and this will ensure that tag is used going forward
                        }

                        tagsToInsert.Add(tagToInsert);
                    }

                    // replace tags with context-connected ones
                    row.Tags.Clear();
                    tagsToInsert.ForEach(t => row.Tags.Add(t));
                }
            }
        }
    }
}
