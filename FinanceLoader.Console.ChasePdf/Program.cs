using org.apache.pdfbox.pdmodel;
using org.apache.pdfbox.util;
using System;
using System.Globalization;
using System.Text.RegularExpressions;

namespace ChasePdfParser
{
    class Program
    {
        private static string ExtractTextFromPdf(string path)
        {
            PDDocument doc = null;
            try
            {
                doc = PDDocument.load(path);
                PDFTextStripper stripper = new PDFTextStripper();
                return stripper.getText(doc);
            }
            finally
            {
                doc?.close();
            }
        }

        static void Main(string[] args)
        {
            string path = args[0];
            string pdfText = ExtractTextFromPdf(path);

            Console.WriteLine(pdfText);

            var isChase = new Regex(@"www\.chase\.com", RegexOptions.Multiline);
            if (isChase.IsMatch(pdfText))
            {
                Console.WriteLine("This is a chase.com PDF");
            }

            // Payment Due Date: 09/22/18
            var yearRegex = new Regex(@"^Payment Due Date: (?<date>\d{2}\/\d{2}\/\d{2})$", RegexOptions.Multiline);
            var yearMatch = yearRegex.Match(pdfText);
            int year = 0;
            if (yearMatch.Success)
            {
                var dateString = yearMatch.Groups["date"].Captures[0].Value;
                var date = DateTime.ParseExact(dateString, "dd/MM/yy", CultureInfo.InvariantCulture);
                year = date.Year;
                Console.WriteLine("YEAR: " + date.Year);
            }

            // 08/06 Payment Thank You - Web -3,994.47
            var transactionRegex = new Regex(@"^(?<month>\d{2})\/(?<day>\d{2})\s+(?<description>.+)\s+(?<value>-?\d+(,\d+)*\.\d{2})$", RegexOptions.Multiline);
            foreach (Match transactionMatch in transactionRegex.Matches(pdfText))
            {
                var month = int.Parse(transactionMatch.Groups["month"].Value);
                var day = int.Parse(transactionMatch.Groups["day"].Value);
                var description = transactionMatch.Groups["description"].Value;
                var value = decimal.Parse(transactionMatch.Groups["value"].Value.Replace(",", ""));

                Console.WriteLine($"{new DateTime(year, month, day).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)}, {description}, {value}");
            }
        }
    }
}
