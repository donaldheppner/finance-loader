using System;
using System.Collections.Generic;
using System.Linq;
using FinanceLoader.Common;
using FinanceLoader.Common.Tables;
using Microsoft.WindowsAzure.Storage.Table;

using static FinanceLoader.Common.AuthenticationUtil;

namespace FinanceLoader.Console.DataScrubber
{
    class Program
    {
        public class ConsoleLog : ILog
        {
            public void Error(string message, Exception ex = null, string source = null)
            {
                System.Console.WriteLine($"ERRR: {message}");
                if (ex != null)
                {
                    System.Console.WriteLine(ex);
                }
            }

            public void Flush() { }

            public void Info(string message, string source = null)
            {
                System.Console.WriteLine($"INFO: {message}");
            }

            public void Verbose(string message, string source = null)
            {
                System.Console.WriteLine($"VERB: {message}");
            }

            public void Warning(string message, string source = null)
            {
                System.Console.WriteLine($"WARN: {message}");
            }
        }

        class Duplicates : List<Duplicate>
        {
            private Duplicate FindDuplicate(string transactionId)
            {
                Duplicate result = null;

                foreach (var duplicate in this)
                {
                    if (duplicate.Contains(transactionId))
                    {
                        result = duplicate;
                        break;
                    }
                }

                return result;
            }

            public void Add(TransactionTable value, IEnumerable<TransactionTable> matches)
            {
                if (FindDuplicate(value.TransactionId) == null)
                {
                    Add(new Duplicate(value, matches));
                }
            }
        }

        class Duplicate : List<TransactionTable>
        {
            public Duplicate(TransactionTable value, IEnumerable<TransactionTable> matches)
            {
                Add(value);
                AddRange(matches);
            }

            public bool Contains(string transactionId)
            {
                return this.Any(d => d.TransactionId == transactionId);
            }
        }

        static void Main(string[] args)
        {
            // set some variables used in the web environment
            Environment.SetEnvironmentVariable("Production", "false");
            Environment.SetEnvironmentVariable("AzureWebJobsStorage", "UseDevelopmentStorage=true");

            var userCondition = TableQuery.GenerateFilterCondition(AzureTableHelper.PartitionKey, QueryComparisons.Equal, NameIdentifier);

            // get all the records
            var result = AzureTableHelper.Query<TransactionTable>(TransactionTable.TableName, userCondition).Result;

            var duplicates = new Duplicates();

            foreach (var row in result)
            {
                var matches = TransactionOperations.MatchAll(row, result).ToList();
                if (matches.Count > 0)
                {
                    duplicates.Add(row, matches);   // only adds what isn't already in there
                }
            }

            // drop all but one from each duplicate (keep the nulls)
            foreach (var duplicate in duplicates)
            {
                // find the keeper
                var keeper = duplicate.FirstOrDefault(t => t.Credit == null || t.Debit == null) ?? duplicate.First();

                var duplicatesToRemove = duplicate.Where(d => d.TransactionId != keeper.TransactionId);

                foreach (var dupe in duplicatesToRemove)
                {
                    AzureTableHelper.Delete(TransactionTable.TableName, dupe).Wait();
                }
            }
        }
    }
}
