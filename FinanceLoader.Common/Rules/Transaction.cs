using System;
using System.Collections.Generic;
using System.Linq;
using FinanceLoader.Common.Values;

namespace FinanceLoader.Common.Rules
{
    public class Transaction
    {
        public string TransactionId { get; set; }
        public int TransactionDate { get; set; }
        public string Description { get; set; }
        public decimal? Debit { get; set; }
        public decimal? Credit { get; set; }
        public decimal? Balance { get; set; }
        public string Source { get; set; }
        public string Category { get; set; }
        public string CategoryOverride { get; set; }
        public List<string> Tags { get; } = new List<string>();
        public List<string> TagsOverride { get; } = new List<string>();
        public ITransactionRule MatchedRule { get; private set; }
        public string Raw { get; set; }

        /// <summary>
        /// 
        /// </summary>
        /// <param name="rules"></param>
        /// <returns>The rules that applied to the transaction. Empty if none, 1 if applied, 2 if conflict</returns>
        public List<ITransactionRule> ApplyRules(IEnumerable<ITransactionRule> rules)
        {
            if(rules == null) throw new ArgumentNullException(nameof(rules));

            var matchedRules = rules.Where(r => r.IsMatch(this)).ToList();

            if (matchedRules.Count > 0)
            {
                // execute only the rule with the lowest precedence
                int minPrecedence = matchedRules.Min(r => r.Precedence);
                matchedRules = matchedRules.Where(r => r.Precedence == minPrecedence).ToList();

                if (matchedRules.Count == 1)
                {
                    var rule = matchedRules[0];
                    rule.Exeucte(this);
                    MatchedRule = rule;
                }
            }

            return matchedRules;
        }

        public static Transaction FromValue(TransactionValue transaction)
        {
            var result = new Transaction
            {
                TransactionId = transaction.TransactionId,
                TransactionDate = transaction.TransactionDate,
                Description = transaction.Description,
                Credit = transaction.Credit,
                Debit = transaction.Debit,
                Balance = transaction.Balance,
                Source = transaction.Source,
                CategoryOverride = transaction.CategoryOverride
            };

            if (transaction.TagsOverride != null && transaction.TagsOverride.Length > 0)
            {
                result.TagsOverride.AddRange(transaction.TagsOverride);
            }

            return result;
        }
    }
}
