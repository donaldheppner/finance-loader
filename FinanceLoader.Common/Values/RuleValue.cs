using System;
using System.Collections.Generic;
using Newtonsoft.Json;

namespace FinanceLoader.Common.Values
{
    public class ValueConstraintValue : IEquatable<ValueConstraintValue>
    {
        [JsonProperty("min")]
        public decimal? Min { get; set; }
        [JsonProperty("max")]
        public decimal? Max { get; set; }
        [JsonProperty("value")]
        public decimal? Value { get; set; }

        public bool Equals(ValueConstraintValue other)
        {
            if (ReferenceEquals(null, other)) return false;
            if (ReferenceEquals(this, other)) return true;
            return Min == other.Min && Max == other.Max && Value == other.Value;
        }

        public override bool Equals(object obj)
        {
            return Equals(obj as ValueConstraintValue);
        }

        public override int GetHashCode()
        {
            unchecked
            {
                var hashCode = Min.GetHashCode();
                hashCode = (hashCode * 397) ^ Max.GetHashCode();
                hashCode = (hashCode * 397) ^ Value.GetHashCode();
                return hashCode;
            }
        }
    }

    public class RuleValue : IEquatable<RuleValue>
    {
        [JsonProperty("id")]
        public string RuleId { get; set; }
        [JsonProperty("category")]
        public string Category { get; set; }
        [JsonProperty("description")]
        public string Description { get; set; }
        [JsonProperty("notDescription")]
        public string NotDescription { get; set; }
        [JsonProperty("source")]
        public string Source { get; set; }
        [JsonProperty("debit")]
        public ValueConstraintValue Debit { get; set; }
        [JsonProperty("credit")]
        public ValueConstraintValue Credit { get; set; }
        [JsonProperty("balance")]
        public ValueConstraintValue Balance { get; set; }
        [JsonProperty("tags")]
        public string[] Tags { get; set; }
        [JsonProperty("precedence")]
        public int Precedence { get; set; }

        private static readonly DefaultComparer Comparer = new DefaultComparer();

        public class ComparerNoId : IEqualityComparer<RuleValue>
        {
            public virtual bool Equals(RuleValue x, RuleValue y)
            {
                if (x == null && y == null) return true;
                if (x == null) return false;
                if (y == null) return false;
                if (Object.ReferenceEquals(x, y)) return true;

                return string.Equals((string) x.Category, (string) y.Category) &&
                       string.Equals((string) x.Description, (string) y.Description) &&
                       string.Equals((string) x.NotDescription, (string) y.NotDescription) && string.Equals((string) x.Source, (string) y.Source) &&
                       Object.Equals(x.Debit, y.Debit) && Object.Equals(x.Credit, y.Credit) && Object.Equals(x.Balance, y.Balance) &&
                       Object.Equals(x.Tags, y.Tags) && x.Precedence == y.Precedence;
            }

            public virtual int GetHashCode(RuleValue obj)
            {
                unchecked
                {
                    var hashCode = obj.Category != null ? obj.Category.GetHashCode() : 0;
                    hashCode = (hashCode * 397) ^ (obj.Description != null ? obj.Description.GetHashCode() : 0);
                    hashCode = (hashCode * 397) ^ (obj.NotDescription != null ? obj.NotDescription.GetHashCode() : 0);
                    hashCode = (hashCode * 397) ^ (obj.Source != null ? obj.Source.GetHashCode() : 0);
                    hashCode = (hashCode * 397) ^ (obj.Debit != null ? obj.Debit.GetHashCode() : 0);
                    hashCode = (hashCode * 397) ^ (obj.Credit != null ? obj.Credit.GetHashCode() : 0);
                    hashCode = (hashCode * 397) ^ (obj.Balance != null ? obj.Balance.GetHashCode() : 0);
                    hashCode = (hashCode * 397) ^ (obj.Tags != null ? obj.Tags.GetHashCode() : 0);
                    hashCode = (hashCode * 397) ^ obj.Precedence;
                    return hashCode;
                }
            }
        }

        public class DefaultComparer : ComparerNoId
        {
            public override bool Equals(RuleValue x, RuleValue y)
            {
                if (x == null && y == null) return true;
                if (x == null) return false;
                if (y == null) return false;
                if (Object.ReferenceEquals(x, y)) return true;

                return base.Equals(x, y) && string.Equals((string) x.RuleId, (string) y.RuleId);
            }

            public override int GetHashCode(RuleValue obj)
            {
                return (base.GetHashCode(obj) * 397) ^ (obj.RuleId != null ? obj.RuleId.GetHashCode() : 0);
            }
        }

        public override bool Equals(object obj)
        {
            return Equals(obj as RuleValue);
        }

        public override int GetHashCode()
        {
            return Comparer.GetHashCode(this);
        }

        public bool Equals(RuleValue obj)
        {
            // ReSharper disable once SuspiciousTypeConversion.Global
            return Comparer.Equals(obj);
        }
    }
}
