using System;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;
using FinanceLoader.Common.Values;

namespace FinanceLoader.Common.Rules
{
    public class TransactionRule : ITransactionRule
    {
        private TransactionRule()
        {
            const int defaultPrecedence = 1;

            Actions = new List<IAction>();
            Precedence = defaultPrecedence;
        }

        public TransactionRule(string id, string description, string category, params string[] tags) : this()
        {
            if(string.IsNullOrEmpty(category)) throw new ArgumentNullException(nameof(category));

            Id = id;
            Description = description;

            Actions.Add(new CategorizeAction(category));

            if (tags != null)
            {
                foreach (var tag in tags)
                {
                    Actions.Add(new TagAction(tag));
                }
            }
        }

        public string Id { get; }
        public string Description { get; }
        public string NotDescription { get; set; }
        public string Source { get; set; }
        public ValueRule Debit { get; set; }
        public ValueRule Credit { get; set; }
        public ValueRule Balance { get; set; }
        public int Precedence { get; set; }

        public IList<IAction> Actions { get; }

        public bool Exeucte(Transaction transaction)
        {
            bool result = false;

            if (IsMatch(transaction))
            {
                result = true;
                foreach (var action in Actions)
                {
                    action.ApplyAction(transaction);
                }
            }

            return result;
        }

        public bool IsMatch(Transaction transaction)
        {
            bool result = string.IsNullOrEmpty(Description) ||
                          Regex.IsMatch(transaction.Description, Description, RegexOptions.IgnoreCase);

            result = result &&
                     (string.IsNullOrEmpty(NotDescription) ||
                     !Regex.IsMatch(transaction.Description, NotDescription, RegexOptions.IgnoreCase));

            result = result &&
                     (string.IsNullOrEmpty(Source) ||
                      Regex.IsMatch(transaction.Source, Source, RegexOptions.IgnoreCase));

            result = result &&
                     (Debit == null || Debit.IsMatch(transaction.Debit)) &&
                     (Credit == null || Credit.IsMatch(transaction.Credit)) &&
                     (Balance == null || Balance.IsMatch(transaction.Balance));

            return result;
        }

        public static TransactionRule FromValue(RuleValue rule)
        {
            return new TransactionRule(rule.RuleId, rule.Description, rule.Category, rule.Tags)
            {
                NotDescription = rule.NotDescription,
                Precedence = rule.Precedence,
                Source = rule.Source,
                Credit = ValueRule.FromValue(rule.Credit),
                Debit = ValueRule.FromValue(rule.Debit),
                Balance = ValueRule.FromValue(rule.Balance)
            };
        }

        public override string ToString()
        {
            var result = new StringBuilder();

            if (!string.IsNullOrEmpty(Description)) result.AppendFormat((string) "Description: {0}", (object) Description);
            if (!string.IsNullOrEmpty(NotDescription)) result.AppendFormat((string) "Not description: {0}", (object) NotDescription);
            if (!string.IsNullOrEmpty(Source)) result.AppendFormat((string) "Source: {0}", (object) Source);
            if (Debit != null) result.AppendFormat((string) "Debit: {0}", (object) Debit);
            if (Credit != null) result.AppendFormat((string) "Credit: {0}", (object) Credit);
            if (Balance != null) result.AppendFormat((string) "Balance: {0}", (object) Balance);

            return result.ToString();
        }
    }
}
