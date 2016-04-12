using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using FinanceLoader.Core.Entities;
using Newtonsoft.Json;
using System.ComponentModel;

namespace FinanceLoader.Core.Rules
{
    public class TransactionRule : ITransactionRule
    {
        public TransactionRule()
        {
            Actions = new List<IAction>();
            Precedence = 1; // default
        }

        public TransactionRule(string description, params IAction[] actions) : this()
        {
            Description = description;
            Actions = actions;
        }

        public TransactionRule(string description, params string[] categoryAndTags) : this()
        {
            Description = description;
            for (var i = 0; i < categoryAndTags.Length; i++)
            {
                if(i == 0) Actions.Add(new CategorizeAction(categoryAndTags[i]));
                else Actions.Add(new TagAction(categoryAndTags[i]));
            }
        }

        public string Description { get; set; }
        public string DescriptionNotMatch { get; set; }
        public string Source { get; set; }
        public ValueRule Debit { get; set; }
        public ValueRule Credit { get; set; }
        public ValueRule Balance { get; set; }
        public int Precedence { get; set; }

        public IList<IAction> Actions { get; }


        public bool Exeucte(int index, Transaction[] data)
        {
            if (data == null) throw new ArgumentNullException(nameof(data));
            if (index < 0 || index > data.Length) throw new ArgumentOutOfRangeException(nameof(index));
            if (data.Length == 0) throw new ArgumentException("Argument is empty collection", nameof(data));

            bool result = false;

            var element = data[index];
            if (!element.IsDeleted && IsMatch(index, data))
            {
                result = true;
                foreach (var action in Actions)
                {
                    action.ApplyAction(index, data);
                }
            }

            return result;
        }

        public bool IsMatch(int index, Transaction[] data)
        {
            if (data == null) throw new ArgumentNullException(nameof(data));
            if (index < 0 || index > data.Length) throw new ArgumentOutOfRangeException(nameof(index));
            if (data.Length == 0) throw new ArgumentException("Argument is empty collection", nameof(data));

            var element = data[index];
            bool result = string.IsNullOrEmpty(Description) ||
                          Regex.IsMatch(element.Description, Description, RegexOptions.IgnoreCase);

            result = result &&
                     (string.IsNullOrEmpty(DescriptionNotMatch) ||
                     !Regex.IsMatch(element.Description, DescriptionNotMatch, RegexOptions.IgnoreCase));

            result = result &&
                     (string.IsNullOrEmpty(Source) ||
                      string.Equals(element.Source.Name, Source, StringComparison.InvariantCultureIgnoreCase));

            result = result &&
                     (Debit == null || Debit.IsMatch(element.Debit)) &&
                     (Credit == null || Credit.IsMatch(element.Credit)) &&
                     (Balance == null || Balance.IsMatch(element.Balance));

            return result;
        }
    }
}
