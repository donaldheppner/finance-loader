using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using FinanceLoader.Core.Results;

namespace FinanceLoader.Core.Rules
{
    class AccountRule : IAccountRule
    {
        public AccountRule()
        {
            Actions = new List<IAction>();
        }

        public AccountRule(string description, params IAction[] actions)
        {
            Description = description;
            Actions = actions;
        }

        public AccountRule(string description, params string[] categoryAndTags) : this()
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

        public IList<IAction> Actions { get; }

        public void Exeucte(int index, CategorizedAccountData[] data)
        {
            var element = data[index];
            if (!element.IsDeleted && IsMatch(element))
            {
                foreach (var action in Actions)
                {
                    action.ApplyAction(index, data);
                }
            }
        }

        private bool IsMatch(CategorizedAccountData element)
        {
            bool result = string.IsNullOrEmpty(Description) ||
                          Regex.IsMatch(element.Description, Description, RegexOptions.IgnoreCase);

            result = string.IsNullOrEmpty(DescriptionNotMatch) ||
                          !Regex.IsMatch(element.Description, DescriptionNotMatch, RegexOptions.IgnoreCase);

            result = result &&
                     (string.IsNullOrEmpty(Source) ||
                      string.Equals(element.Source.Source, Source, StringComparison.InvariantCultureIgnoreCase));

            result = result &&
                     (Debit == null || Debit.IsMatch(element.Debit)) &&
                     (Credit == null || Credit.IsMatch(element.Credit)) &&
                     (Balance == null || Balance.IsMatch(element.Balance));

            return result;
        }
    }
}
