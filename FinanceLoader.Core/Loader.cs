using System;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using FinanceLoader.Core.Entities;
using FinanceLoader.Core.Parser;

namespace FinanceLoader.Core
{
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
            var data = await ReadData(stream);
            var accountData = LoadData(data);
            accountData = RemoveDuplicates(accountData);

            await InsertData(accountData);
        }

        public async Task<string[][]> ReadData(Stream stream)
        {
            List<string[]> result = new List<string[]>();

            using (TextReader reader = new StreamReader(stream))
            {
                for (string line = await reader.ReadLineAsync(); line != null; line = await reader.ReadLineAsync())
                {
                    line = line.Trim();
                    if (string.IsNullOrEmpty(line)) continue;

                    var parsedLine = new List<string>();
                    bool inQuote = false;

                    var value = new StringBuilder();
                    foreach (char c in line)
                    {
                        switch (c)
                        {
                            case '"':
                                if (!inQuote)
                                {
                                    inQuote = true;
                                    if (value.Length > 0) value.Append(c);  // double-double-quotes escape double-quotes
                                }
                                else
                                {
                                    inQuote = false;
                                }
                                break;
                            case ',':
                                if (inQuote)
                                {
                                    value.Append(c);
                                }
                                else
                                {
                                    parsedLine.Add(value.ToString());
                                    value.Clear();
                                }
                                break;
                            default:
                                value.Append(c);
                                break;
                        }
                    }

                    // last value
                    if(value.Length > 0) parsedLine.Add(value.ToString());
                    result.Add(parsedLine.ToArray());
                    //result.Add(line.Split(',').Select(x => x.Trim().Trim('\"')).ToArray());
                }
            }

            return result.ToArray();
        }

        public AccountData[] LoadData(string[][] data)
        {
            return _parser.LoadAccountData(data);
        }

        public AccountData[] RemoveDuplicates(AccountData[] data)
        {
            // assume all data comes from the same source
            string source = data[0].Source.Source;

            // get the earliest date from the source data
            DateTime earliestDate = data.Min(d => d.TransactionDate);

            // pull the records for that source who date matches or comes later than the earliest date in the data
            var previousAccountData = CreateContext().AccountData.Where(a => a.TransactionDate >= earliestDate && a.Source.Source == source).ToArray();

            // filter the data (O(n^2))
            return data.Where(item => !previousAccountData.Contains(item, new AccountData.DuplicateComparer())).ToArray();
        }

        public async Task<int> InsertData(AccountData[] data)
        {
            FinanceLoaderDbContext context = CreateContext();
            
            // load all the sources
            var sources = context.AccountSources.ToDictionary(s=>s.Source, s=>s);

            // associate existing sources
            foreach (var row in data)
            {
                AccountSource source;
                if (sources.TryGetValue(row.Source.Source, out source))
                    row.Source = source;
            }

            // insert
            context.AccountData.AddRange(data);

            return await context.SaveChangesAsync();
        }
    }
}
