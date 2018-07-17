using System.Text;
using FinanceLoader.Functions.Values;

namespace FinanceLoader.Functions.Rules
{
    internal class ValueRule
    {
        public ValueRule(decimal? min = null, decimal? max = null, decimal? value = null)
        {
            Min = min;
            Max = max;
            Value = value;
        }

        public decimal? Min { get; set; }
        public decimal? Max { get; set; }
        public decimal? Value { get; set; }

        public bool IsMatch(decimal? value)
        {
            return value != null &&
                   (Min == null || value >= Min) &&
                   (Max == null || value <= Max) &&
                   (Value == null || value == Value);
        }

        public static ValueRule FromValue(ValueConstraintValue value)
        {
            return value == null ? null : new ValueRule(value.Min, value.Max, value.Value);
        }

        public override string ToString()
        {
            var result = new StringBuilder();

            if (Min != null) result.AppendFormat("Min: {0}", Min);
            if (Max != null) result.AppendFormat("Max: {0}", Max);
            if (Value != null) result.AppendFormat("Value: {0}", Value);

            return result.ToString();
        }
    }
}
