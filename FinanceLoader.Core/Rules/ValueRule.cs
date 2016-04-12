using Newtonsoft.Json;

namespace FinanceLoader.Core.Rules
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

        public bool IsMatch(decimal value)
        {
            return (Min == null || value >= Min) &&
                   (Max == null || value <= Max) &&
                   (Value == null || value == Value);

        }
    }
}
