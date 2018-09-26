using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using FinanceLoader.Common.Values;
using Spire.Pdf;

namespace FinanceLoader.Common.Parser.Pdf
{
    public interface IPdfParser
    {
        bool MatchFormat(string document);
        IEnumerable<TransactionValue> ParseTransactions(string document);
    }

    public class ChaseMonthlyStatementParser : IPdfParser
    {
        public bool MatchFormat(string document)
        {
            throw new NotImplementedException();
        }

        public IEnumerable<TransactionValue> ParseTransactions(string document)
        {
            throw new NotImplementedException();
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
            using (PdfDocument document = new PdfDocument())
            {
                //document....LoadFromFile(path);

                var result = new StringBuilder();
                foreach (PdfPageBase page in document.Pages)
                {
                    result.Append(page.ExtractText());
                }

                return result.ToString();
            }
        }


        public IEnumerable<TransactionValue> Parse(Stream data)
        {

            throw new NotImplementedException();
        }

        public bool TryParse(Stream data, out IEnumerable<TransactionValue> transactions)
        {
            throw new NotImplementedException();
        }

        public bool IsMatch(string filename)
        {
            throw new NotImplementedException();
        }
    }
}
