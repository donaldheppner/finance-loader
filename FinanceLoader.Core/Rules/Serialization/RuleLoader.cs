using System.Collections.Generic;

namespace FinanceLoader.Core.Rules.Serialization
{
    class RuleLoader
    {
        ITransactionRule[] LoadRules(RulesValue rules)
        {
            var result = new List<ITransactionRule>();

            foreach(var category in rules.Categories)
            {
                var categorizeAction = new CategorizeAction(category.Name);
                foreach(var rule in category.Rules)
                {
                    var transactionRule = new TransactionRule()
                    {
                        Description = rule.Description,
                        DescriptionNotMatch = rule.DescriptionNotMatch,
                        Debit = LoadValueRule(rule.Debit),
                        Credit = LoadValueRule(rule.Credit),
                        Balance = LoadValueRule(rule.Balance),
                        Source = rule.Source,
                        Precedence = rule.Precedence                        
                    };

                    if(!string.IsNullOrEmpty(rule.Tags))
                    {
                        transactionRule.Actions.Add(new TagAction(rule.Tags.Split(',')));
                    }

                    transactionRule.Actions.Add(categorizeAction);

                    result.Add(transactionRule);
                }
            }

            return result.ToArray();
        }

        ValueRule LoadValueRule(ValueRuleValue value)
        {
            ValueRule result;

            if (value != null)
            {
                result = new ValueRule
                {
                    Min = value.Min,
                    Max = value.Max,
                    Value = value.Value
                };
            }
            else result = null;

            return result;
        }
    }
}
