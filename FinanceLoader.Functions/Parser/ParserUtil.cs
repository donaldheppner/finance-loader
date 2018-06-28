using System;

namespace FinanceLoader.Functions.Parser
{
    public static class ParserUtil
    {
        public static int GetDate(DateTime date)
        {
            return (date.Year * 10000) + (date.Month * 100) + date.Day;
        }
    }
}
