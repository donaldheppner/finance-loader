 using System.Data.SqlClient;
 using System.Diagnostics;
using System.IO;
 using System.Linq;
 using FinanceLoader.Core;
 using FinanceLoader.Core.Entities;
 using FinanceLoader.Core.Parser;
using FinanceLoader.Core.Rules;

namespace FinancialLoader.Console
{
    class Program
    {
        static void Main(string[] args)
        {
            Trace.WriteLine("args: " + string.Join(", ", args));

            using (Stream reader = new FileStream(args[0], FileMode.Open))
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
                int recordsInserted = loader.InsertData(cleanedTransactions).Result;

                Trace.TraceInformation("Inserted: " + recordsInserted + " records");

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
    }
}
