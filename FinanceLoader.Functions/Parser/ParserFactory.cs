using System;

namespace FinanceLoader.Functions.Parser
{
    public static class ParserFactory
    {
        private static readonly IParser[] Parsers =
        {
            new PncExportParser(),
            new TdCreditCardParser(),
            new WellsFargoParser(),
            new CapitalOneCreditCardParser(),
            new ChaseCreditCardParserSevenColumn(),
            new ChaseCreditCardParserFiveColumn(),
            new LegacyDatabaseParser()
        };

        /// <summary>
        /// Returns a parser if one is found, otherwise <c>null</c>. Throws an exception if multiple parsers are matched.
        /// </summary>
        public static IParser GetParser(string lineOne, string lineTwo)
        {
            IParser result = null;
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
