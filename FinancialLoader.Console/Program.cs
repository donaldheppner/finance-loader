using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Resources;
using FinanceLoader.Core;
using FinanceLoader.Core.Entities;
using FinanceLoader.Core.Parser;
using FinanceLoader.Core.Rules;
using FinanceLoader.Core.Rules.Serialization;
using Newtonsoft.Json;
using System.Text;

namespace FinancialLoader.Console
{
    class Program
    {
        private static void LoaderToArchive(string file)
        {
            Loader loader = new Loader(new AggregateParser(new PncExportParser(), new TdCreditCardParser(), new WellsFargoParser()));

            string[][] streamData;
            using (Stream reader = new FileStream(file, FileMode.Open))
            {
                // read data
                streamData = CsvUtil.ReadData(reader).Result;
            }

            // load data
            var transactions = loader.LoadData(streamData);

            // run the rules engine
            var engine = new RulesEngine();
            engine.Execute(transactions);

            // save data
            using(Stream writerStream = new FileStream("archive.csv", FileMode.Create))
            {
                using(TextWriter writer = new StreamWriter(writerStream))
                {
                    Database.Save(transactions, writer);
                }
            }
        }

        private static void LoaderRoundTrip(string file)
        {
            using (Stream reader = new FileStream(file, FileMode.Open))
            {
                // initialize connection string

                //Data Source = (LocalDB)\MSSQLLocalDB; AttachDbFilename = C:\Projects\FinanceLoader\FinancialLoader.Console\finance.mdf; Integrated Security = True
                var fileConnectionString = new SqlConnectionStringBuilder
                {
                    DataSource = @"(LocalDB)\MSSQLLocalDB",
                    IntegratedSecurity = true,
                    AttachDBFilename = @"C:\Projects\FinanceLoader\FinancialLoader.Console\finance.mdf"//@"|DataDirectory|\" + "finance.mdf"
                }.ToString();

                //Data Source=QUICKSILVER;Initial Catalog=finance;Integrated Security=True
                var databaseConnectionString = new SqlConnectionStringBuilder
                {
                    DataSource = "QUICKSILVER",
                    IntegratedSecurity = true,
                    InitialCatalog = "finance"
                }.ToString();


                FinanceLoaderDbContext.ConnectionString = databaseConnectionString;

                Loader loader = new Loader(new AggregateParser(new PncExportParser(), new TdCreditCardParser(), new WellsFargoParser()));
                // read data
                var streamData = CsvUtil.ReadData(reader).Result;

                // load data
                var streamTransactions = loader.LoadData(streamData);

                // remove duplicates (based on what was previously loaded in the database)
                var cleanedTransactions = loader.RemoveDuplicates(streamTransactions);

                // insert data
                // int recordsInserted = loader.InsertData(cleanedTransactions).Result;
                //
                //Trace.TraceInformation("Inserted: " + recordsInserted + " records");

                // run the rules engine
                using (var context = FinanceLoaderDbContext.Create())
                {
                    var transactions = context.Transactions.ToArray();

                    var engine = new RulesEngine();
                    engine.Execute(transactions);

                    loader.ReconcileReferences(transactions, context);

                    context.SaveChangesAsync().Wait();
                }
                //Trace.WriteLine(categorizedData);

            }
        }

        private static void WriteARule()
        {
            // write a rule
            // new TransactionRule { Description = @"COSTCO", Debit = new ValueRule(max: 700), Actions = { new CategorizeAction(Categories.Groceries)}, Precedence = 2 },
            var ruleToWrite = new RulesValue
            {
                Categories = new System.Collections.Generic.List<CategoryValue>()
                {
                    new CategoryValue
                    {
                        Name = "Groceries",
                        Rules = new System.Collections.Generic.List<TransactionRuleValue>()
                        {
                            new TransactionRuleValue
                            {
                                Description = "COSTCO",
                                Debit = new ValueRuleValue { Max = 700 },
                                Precedence = 1,
                                Tags = "One,Two"
                            }
                        }
                    }
                }
            };

            StringBuilder builder = new StringBuilder();
            using (var writer = new StringWriter(builder))
            {
                JsonSerializer.Create().Serialize(writer, ruleToWrite);
            }

            Trace.WriteLine(builder);
        }

        /// <summary>
        /// -d database file
        /// -r rules file
        /// -a file to add
        /// -o output
        /// </summary>
        /// <param name="args"></param>
        static void Main(string[] args)
        {
            Trace.WriteLine("args: " + string.Join(", ", args));

            string databaseFile = null;
            string rulesFile = null;
            string fileToAdd = null;
            string outputFile = null;

            for (int i = 0; i < args.Length; i += 2)
            {
                string currentSwitch = args[i];
                if(!(args.Length > i + 1)) throw new InvalidOperationException("No file specified for switch: " + currentSwitch);
                string currentFile = args[i + 1];

                switch (currentSwitch)
                {
                    case "-d":
                        databaseFile = currentFile;
                        break;
                    case "-r":
                        rulesFile = currentFile;
                        break;
                    case "-a":
                        fileToAdd = currentFile;
                        break;
                    case "-o":
                        outputFile = currentFile;
                        break;
                    default:
                        throw new InvalidOperationException("Malformed parameters: " + string.Join(" ", args));
                }
            }

            // handle input problems
            if (databaseFile == null) System.Console.WriteLine("No database file specified");
            if (rulesFile == null) throw new InvalidOperationException("Missing rules file");
            if (fileToAdd == null) throw new InvalidOperationException("Missing file to add to the database");
            if (outputFile == null) System.Console.WriteLine("No output file specified");

            if (databaseFile == null && outputFile == null) throw new InvalidOperationException("At least one of database or output must be specified");

            // load transactions (if any)
            var databaseTransactions = new List<Transaction>();
            if (databaseFile != null)
            {
                using (var stream = new FileStream(databaseFile, FileMode.Open))
                {
                    databaseTransactions.AddRange(Database.Load(stream).Result);
                }
            }

            // load rules
            ITransactionRule[] rules;
            using (var stream = new FileStream(rulesFile, FileMode.Open))
            {
                rules = RuleLoader.LoadRules(stream);
            }

            // load new transactions and appends them to the list of existing transactions
            Loader loader = new Loader(new AggregateParser(new PncExportParser(), new TdCreditCardParser(), new WellsFargoParser()));
            Transaction[] newTransactions;
            using (var stream = new FileStream(fileToAdd, FileMode.Open))
            {
                newTransactions = loader.LoadData(stream).Result;
            }

            // remove duplicates
            newTransactions = loader.RemoveDuplicates(databaseTransactions, newTransactions);
            databaseTransactions.AddRange(newTransactions);

            var allTransactions = databaseTransactions.ToArray();

            // run the rules
            new RulesEngine(rules).Execute(allTransactions);

            // save the results (to output, should be output and/or database)
            if (outputFile != null)
            {
                using (var stream = new FileStream(outputFile, FileMode.Create))
                {
                    Database.Save(allTransactions, stream);
                }
            }


            //LoaderRoundTrip(args[0]);
            //WriteARule();
            //LoaderToArchive(args[0]);
        }
    }
}

