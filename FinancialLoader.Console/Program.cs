using System.Diagnostics;
using System.IO;
using FinanceLoader.Core;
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
                Loader loader = new Loader(new AggregateParser(new PncExportParser(), new TdCreditCardParser(), new WellsFargoParser()));
                var loadedData = loader.ReadData(reader).Result;
                var accountData = loader.LoadData(loadedData);

                var engine = new RulesEngine();
                var categorizedData = engine.Execute(accountData);

                Trace.WriteLine(categorizedData);
            }
        }
    }
}
