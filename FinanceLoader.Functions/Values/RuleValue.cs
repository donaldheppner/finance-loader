namespace FinanceLoader.Functions.Values
{
    public class ValueConstraintValue
    {
        public decimal Min { get; set; }
        public decimal Max { get; set; }
        public decimal Value { get; set; }
    }

    public class RuleValue
    {
        public string RuleId { get; set; }
        public string Category { get; set; }
        public string Description { get; set; }
        public string Source { get; set; }
        public ValueConstraintValue Credit { get; set; }
        public ValueConstraintValue Debit { get; set; }
        public ValueConstraintValue Balance { get; set; }
        public string[] Tags { get; set; }
        public int Precendence { get; set; }
    }
}
