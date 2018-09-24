using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Spire.Pdf;

namespace FinanceLoader.Console.ChasePdf
{
    static class SpireExtractor
    {
        public static string ExtractText(string path)
        {
            using (PdfDocument document = new PdfDocument())
            {
                document.LoadFromFile(path);

                var result = new StringBuilder();
                foreach (PdfPageBase page in document.Pages)
                {
                    result.Append(page.ExtractText());
                }

                return result.ToString();
            }
        }
    }
}
