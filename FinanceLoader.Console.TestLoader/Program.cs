using FinanceLoader.Common;
using FinanceLoader.Common.Values;
using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using FinanceLoader.Common.Parser.Csv;

namespace FinanceLoader.Console.TestLoader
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

        // loads a file, provided as a command-line argument
        static void Main(string[] args)
        {
            List<TransactionValue> transactions;

            // set some variables used in the web environment
            Environment.SetEnvironmentVariable("Production", "false");
            Environment.SetEnvironmentVariable("AzureWebJobsStorage", "UseDevelopmentStorage=true");

            using (var stream = File.OpenRead(args[0]))
            {
                transactions = ReadTransactions(AuthenticationUtil.NameIdentifier, stream).Result;
            }

            new TransactionOperations(new ConsoleLog()).DeduplicateAndLoad(AuthenticationUtil.NameIdentifier, transactions.ToArray()).Wait();
            System.Console.WriteLine("DONE!");
            System.Console.ReadKey(true);
        }

        public static async Task<List<TransactionValue>> ReadTransactions(string userId, Stream stream)
        {
            var result = new List<TransactionValue>();

            using (var reader = new StreamReader(stream))
            {
                var lineOne = await reader.ReadLineAsync();
                var lineTwo = await reader.ReadLineAsync();

                var parser = CsvParserFactory.GetParser(lineOne, lineTwo);
                // TODO: Just write this to the poison queue
                if (parser == null)
                {
                    throw new InvalidOperationException($"Could not find parser for file");
                }

                // if no header, handle the first line
                if (!parser.HasHeader)
                {
                    result.Add(parser.ParseTransaction(lineOne));
                }
                result.Add(parser.ParseTransaction(lineTwo));

                while (!reader.EndOfStream)
                {
                    var line = await reader.ReadLineAsync();
                    if (string.IsNullOrEmpty(line))
                    {
                        continue;   // gracefully handle blank lines; it happens (especially at the end of files)
                    }

                    result.Add(parser.ParseTransaction(line));
                }
            }

            return result;
        }
    }
}
