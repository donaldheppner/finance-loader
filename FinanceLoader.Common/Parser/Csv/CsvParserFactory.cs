using System;

namespace FinanceLoader.Common.Parser.Csv
{
    public static class CsvParserFactory
    {
        private static readonly ICsvParser[] Parsers =
        {
            new PncExportParser(),
            new TdCreditCardParser(),
            new WellsFargoParser(),
            new CapitalOneCreditCardParser(),
            new ChaseCreditCardParserSevenColumn2(),
            new ChaseCreditCardParserSevenColumn(),
            new ChaseCreditCardParserFiveColumn(),
            new ChaseCreditCardPigParser(),
            new AmericanExpressParser(),
            new AllyBankParser(),
            new LegacyDatabaseParser()
        };

        /// <summary>
        /// Returns a parser if one is found, otherwise <c>null</c>. Throws an exception if multiple parsers are matched.
        /// </summary>
        public static ICsvParser GetParser(string lineOne, string lineTwo)
        {
            ICsvParser result = null;
            foreach (var source in Parsers)
            {
                if (source.MatchFormat(lineOne, lineTwo))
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
}
