using System;

namespace FinanceLoader.Common.Parser
{
    static class ParserFactory
    {
        private static readonly IParser[] Parsers =
        {
            new AggregateCsvParser(),
            new TransactionParser()
        };

        /// <summary>
        /// Returns a parser if one is found, otherwise <c>null</c>. Throws an exception if multiple parsers are matched.
        /// </summary>
        /// <param name="filename">Match is based on filename (at this point)</param>
        /// <returns>A parser, or <c>null</c>.</returns>
        public static bool HasParser(string filename)
        {
            var result = false;
            foreach (var source in Parsers)
            {
                if (source.IsMatch(filename))
                {
                    if (!result)
                    {
                        result = true;
                    }
                    else
                    {
                        throw new InvalidOperationException("Data matches multiple parsers");
                    }
                }
            }

            return result;
        }

        /// <summary>
        /// Returns a parser if one is found, otherwise <c>null</c>. Throws an exception if multiple parsers are matched.
        /// </summary>
        /// <param name="filename">Match is based on filename (at this point)</param>
        /// <returns>A parser, or <c>null</c>.</returns>
        public static IParser GetParser(string filename)
        {
            IParser result = null;
            foreach (var source in Parsers)
            {
                if (source.IsMatch(filename))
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
