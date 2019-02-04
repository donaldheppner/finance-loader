using FinanceLoader.Common;
using FinanceLoader.Common.Parser;
using FinanceLoader.Common.Parser.Pdf;
using FinanceLoader.Common.Values;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text.RegularExpressions;
using TikaOnDotNet.TextExtraction;

namespace FinanceLoader.Console.ChasePdf
{
    public class ChaseMonthlyStatementParser : IPdfParser
    {
        private static readonly Regex IsChase = new Regex(@"www\.chase\.com", RegexOptions.Multiline);
        private static readonly Regex YearRegex = new Regex(@"Payment Due Date:\s*(?<date>\d{2}\/\d{2}\/\d{2})", RegexOptions.Multiline);

        private const string Source = "Chase PDF";

        public bool MatchFormat(string document)
        {
            return IsChase.IsMatch(document);
        }

        public IEnumerable<TransactionValue> ParseTransactions(string document)
        {
            // Payment Due Date: 09/22/18 <-- get the year
            var yearMatch = YearRegex.Match(document);

            int year;
            if (yearMatch.Success)
            {
                var dateString = yearMatch.Groups["date"].Captures[0].Value;
                var date = DateTime.ParseExact(dateString, "MM/dd/yy", CultureInfo.InvariantCulture);
                year = date.Year;
            }
            else
            {
                throw new InvalidOperationException("Year could not be extracted from Chase PDF");
            }

            // 08/06 Payment Thank You - Web     -3,994.47
            var transactionRegex = new Regex(@"(?<month>\d{2})\/(?<day>\d{2})\s+(?<description>.+?)\s+(?<value>-?\d+(,\d+)*\.\d{2})", RegexOptions.Multiline);
            foreach (Match transactionMatch in transactionRegex.Matches(document))
            {
                var month = int.Parse(transactionMatch.Groups["month"].Value);
                var day = int.Parse(transactionMatch.Groups["day"].Value);
                var description = transactionMatch.Groups["description"].Value;
                decimal? value = decimal.Parse(transactionMatch.Groups["value"].Value.Replace(",", ""));

                var date = new DateTime(year, month, day);

                yield return new TransactionValue
                {
                    TransactionDate = ParserUtil.GetDate(date),
                    Description = description,
                    Credit = value < 0 ? -value : null,
                    Debit = value >= 0 ? value : null,
                    Source = Source
                };
            }
        }
    }

    public static class PdfParserFactory
    {
        private static readonly IPdfParser[] Parsers =
        {
            new ChaseMonthlyStatementParser()
        };

        /// <summary>
        /// Returns a parser if one is found, otherwise <c>null</c>. Throws an exception if multiple parsers are matched.
        /// </summary>
        public static IPdfParser GetParser(string document)
        {
            IPdfParser result = null;
            foreach (var source in Parsers)
            {
                if (source.MatchFormat(document))
                {
                    if (result == null)
                    {
                        result = source;
                    }
                    else
                    {
                        throw new Exception("Data matches multiple parsers");
                    }
                }
            }

            return result;
        }
    }

    class AggregatePdfParser : IParser
    {
        private static string ExtractTextFromPdf(Stream data)
        {
            using (var memoryStream = new MemoryStream())
            {
                data.CopyTo(memoryStream);
                return new TextExtractor().Extract(memoryStream.ToArray()).Text;
            }
        }

        public bool TryParse(Stream data, out IEnumerable<TransactionValue> transactions)
        {
            bool result;

            var document = ExtractTextFromPdf(data);
            var parser = PdfParserFactory.GetParser(document);
            if (parser == null)
            {
                transactions = null;
                result = false;
            }
            else
            {
                transactions = parser.ParseTransactions(document);
                result = true;
            }

            return result;
        }

        public bool IsMatch(string filename)
        {
            return filename.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase);
        }
    }

    class Program
    {
        static int Main(string[] args)
        {
            var path = args[0];
            if (path == null)
            {
                System.Console.WriteLine("File not specified");
                return -1;
            }

            string output = Path.ChangeExtension(args[0] ?? "", ".json");

            using (var stream = File.OpenRead(path))
            {
                if (new AggregatePdfParser().TryParse(stream, out var transactions))
                {
                    File.WriteAllText(output, JsonUtil.ToJsonString(transactions));
                }
            }

            return 0;

            //string source = string.Empty;

            //System.Console.WriteLine(pdfText);

            //var isChase = new Regex(@"www\.chase\.com", RegexOptions.Multiline);
            //if (isChase.IsMatch(pdfText))
            //{
            //    System.Console.WriteLine("This is a chase.com PDF");
            //    source = "Chase PDF";
            //}
            //else {return;}

            //// Payment Due Date: 09/22/18
            //var yearRegex = new Regex(@"Payment Due Date:\s*(?<date>\d{2}\/\d{2}\/\d{2})", RegexOptions.Multiline);
            //var yearMatch = yearRegex.Match(pdfText);
            //int year = 0;
            //if (yearMatch.Success)
            //{
            //    var dateString = yearMatch.Groups["date"].Captures[0].Value;
            //    var date = DateTime.ParseExact(dateString, "MM/dd/yy", CultureInfo.InvariantCulture);
            //    year = date.Year;
            //    System.Console.WriteLine("YEAR: " + date.Year);
            //}

            //var transactions = new List<TransactionValue>();

            //// 08/06 Payment Thank You - Web     -3,994.47
            //var transactionRegex = new Regex(@"(?<month>\d{2})\/(?<day>\d{2})\s+(?<description>.+?)\s+(?<value>-?\d+(,\d+)*\.\d{2})", RegexOptions.Multiline);
            //foreach (Match transactionMatch in transactionRegex.Matches(pdfText))
            //{
            //    var month = int.Parse(transactionMatch.Groups["month"].Value);
            //    var day = int.Parse(transactionMatch.Groups["day"].Value);
            //    var description = transactionMatch.Groups["description"].Value;
            //    decimal? value = decimal.Parse(transactionMatch.Groups["value"].Value.Replace(",", ""));

            //    var date = new DateTime(year, month, day);

            //    transactions.Add(new TransactionValue
            //    {
            //        TransactionDate = ParserUtil.GetDate(date),
            //        Description = description,
            //        Credit = value < 0 ? -value : null,
            //        Debit = value >= 0 ? value : null,
            //        Source = source
            //    });

            //    System.Console.WriteLine($"{date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)}, {description}, {value}");

            //    File.WriteAllText(args[1], JsonUtil.ToJsonString(transactions));
            //}
        }
    }
}
