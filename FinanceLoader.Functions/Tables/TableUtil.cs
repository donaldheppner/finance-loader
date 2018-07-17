namespace FinanceLoader.Functions.Tables
{
    static class TableUtil
    {
        public static decimal? Round(this double? value, int decimals)
        {
            return value.HasValue ? (decimal?)decimal.Round((decimal)value.Value, decimals) : null;
        }
    }
}
