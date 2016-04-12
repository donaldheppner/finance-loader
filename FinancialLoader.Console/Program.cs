using System.Data.SqlClient;
using System.Diagnostics;
using System.IO;
using System.Linq;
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
                streamData = loader.ReadData(reader).Result;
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
                    new Saver().Save(transactions, writer);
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
                var streamData = loader.ReadData(reader).Result;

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

        static void Main(string[] args)
        {
            Trace.WriteLine("args: " + string.Join(", ", args));
            //LoaderRoundTrip(args[0]);

            WriteARule();

            LoaderToArchive(args[0]);
        }
    }
}

