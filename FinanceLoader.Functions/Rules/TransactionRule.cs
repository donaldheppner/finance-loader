using System;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;

namespace FinanceLoader.Functions.Rules
{
    internal class TransactionRule : ITransactionRule
    {
        public const int DefaultPrecedence = 1;

        private TransactionRule()
        {
            Actions = new List<IAction>();
            Precedence = DefaultPrecedence;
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

        public override string ToString()
        {
            var result = new StringBuilder();

            if (!string.IsNullOrEmpty(Description)) result.AppendFormat("Description: {0}", Description);
            if (!string.IsNullOrEmpty(NotDescription)) result.AppendFormat("Not description: {0}", NotDescription);
            if (!string.IsNullOrEmpty(Source)) result.AppendFormat("Source: {0}", Source);
            if (Debit != null) result.AppendFormat("Debit: {0}", Debit);
            if (Credit != null) result.AppendFormat("Credit: {0}", Credit);
            if (Balance != null) result.AppendFormat("Balance: {0}", Balance);

            return result.ToString();
        }
    }
}
