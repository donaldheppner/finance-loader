using System.Text;
using FinanceLoader.Common.Values;

namespace FinanceLoader.Common.Rules
{
    public class ValueRule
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

            if (Min != null) result.AppendFormat((string) "Min: {0}", (object) Min);
            if (Max != null) result.AppendFormat((string) "Max: {0}", (object) Max);
            if (Value != null) result.AppendFormat((string) "Value: {0}", (object) Value);

            return result.ToString();
        }
    }
}
