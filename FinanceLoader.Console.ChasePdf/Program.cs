using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text.RegularExpressions;
using FinanceLoader.Common;
using FinanceLoader.Common.Values;
using FinanceLoader.Common.Parser;
using PdfExtract;
using TikaOnDotNet.TextExtraction;

namespace FinanceLoader.Console.ChasePdf
{
    class Program
    {
        static string ExtractText(string fileName)
        {
            using (var pdfStream = File.OpenRead(fileName))
            using (var extractor = new Extractor())
            {
                return extractor.ExtractToString(pdfStream);
            }
        }

        static string ExtractTextTika(string filename)
        {
            return new TextExtractor().Extract(filename).Text;
        }

        static void Main(string[] args)
        {
            string path = args[0];
            string output = args[1];
            //string pdfText = SpireExtractor.ExtractText(path);
            //string pdfText = ExtractText(path);
            string pdfText = ExtractTextTika(path);
            string source = string.Empty;

            System.Console.WriteLine(pdfText);

            var isChase = new Regex(@"www\.chase\.com", RegexOptions.Multiline);
            if (isChase.IsMatch(pdfText))
            {
                System.Console.WriteLine("This is a chase.com PDF");
                source = "Chase PDF";
            }
            else {return;}

            // Payment Due Date: 09/22/18
            var yearRegex = new Regex(@"Payment Due Date:\s*(?<date>\d{2}\/\d{2}\/\d{2})", RegexOptions.Multiline);
            var yearMatch = yearRegex.Match(pdfText);
            int year = 0;
            if (yearMatch.Success)
            {
                var dateString = yearMatch.Groups["date"].Captures[0].Value;
                var date = DateTime.ParseExact(dateString, "MM/dd/yy", CultureInfo.InvariantCulture);
                year = date.Year;
                System.Console.WriteLine("YEAR: " + date.Year);
            }

            var transactions = new List<TransactionValue>();

            // 08/06 Payment Thank You - Web     -3,994.47
            var transactionRegex = new Regex(@"(?<month>\d{2})\/(?<day>\d{2})\s+(?<description>.+?)\s+(?<value>-?\d+(,\d+)*\.\d{2})", RegexOptions.Multiline);
            foreach (Match transactionMatch in transactionRegex.Matches(pdfText))
            {
                var month = int.Parse(transactionMatch.Groups["month"].Value);
                var day = int.Parse(transactionMatch.Groups["day"].Value);
                var description = transactionMatch.Groups["description"].Value;
                decimal? value = decimal.Parse(transactionMatch.Groups["value"].Value.Replace(",", ""));

                var date = new DateTime(year, month, day);

                transactions.Add(new TransactionValue
                {
                    TransactionDate = ParserUtil.GetDate(date),
                    Description = description,
                    Credit = value < 0 ? -value : null,
                    Debit = value >= 0 ? value : null,
                    Source = source
                });

                System.Console.WriteLine($"{date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)}, {description}, {value}");

                File.WriteAllText(args[1], JsonUtil.ToJsonString(transactions));
            }
        }
    }
}
