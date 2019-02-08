using FinanceLoader.Common.Tables;
using FinanceLoader.Common.Values;
using Microsoft.WindowsAzure.Storage.Table;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace FinanceLoader.Common
{
    /// <summary>
    /// Handles creating conditions from a query string for Transaction tables
    /// </summary>
    internal class Condition
    {
        // ^(?<left>.*)\s+(?<operator>and|or|eq)\s+(?<right>.*)$
        private const string LeftGroup = "left";
        private const string OperatorGroup = "operator";
        private const string RightGroup = "right";
        private static readonly string ClauseRegexString =
            $"^(?<{LeftGroup}>.*)\\s+(?<{OperatorGroup}>{String.Join("|", AzureTableHelper.Operators)})\\s+(?<{RightGroup}>.*)$";

        private static readonly Regex ClauseRegex = new Regex(ClauseRegexString);

        private static readonly string[] QueryableFields =
        {
                nameof(TransactionTable.Description), nameof(TransactionTable.TransactionDate), nameof(TransactionTable.Debit), nameof(TransactionTable.Credit)
            };

        #region Validation

        private static string FindLeft(string left)
        {
            var result = QueryableFields.FirstOrDefault(q => q.Equals(left, StringComparison.OrdinalIgnoreCase));
            if (result == null)
            {
                throw new ArgumentException($"Field is not queryable: {left}", nameof(left));
            }

            return result;
        }
        private static bool IsValidOperator(string @operator) => AzureTableHelper.Operators.Contains(@operator.ToLowerInvariant());

        private static bool IsValueValid(string left, string value)
        {
            var result = true;

            if (left.Equals(nameof(TransactionTable.TransactionDate), StringComparison.InvariantCultureIgnoreCase))
            {
                if (!Int32.TryParse(value, out var _))
                {
                    result = false;
                }
            }
            else if (left.Equals(nameof(TransactionValue.Debit), StringComparison.InvariantCultureIgnoreCase) ||
                     left.Equals(nameof(TransactionValue.Credit), StringComparison.InvariantCultureIgnoreCase))
            {
                if (!Double.TryParse(value, out var _))
                {
                    result = false;
                }
            }

            return result;
        }

        #endregion

        public Condition(string left, string @operator, string right)
        {
            Left = FindLeft(left);

            if (IsValidOperator(@operator))
            {
                Operator = @operator.ToLowerInvariant();
            }
            else
            {
                throw new ArgumentException($"Operator is not valid: {@operator}", nameof(@operator));
            }

            if (IsValueValid(Left, right))
            {
                Right = right;
            }
            else
            {
                throw new ArgumentException($"Value: {right} is invalid for field: {Left}");
            }
        }

        public string Left { get; }
        public string Operator { get; }
        public string Right { get; }

        public bool IsBuiltInOperator => AzureTableHelper.BuiltInOperators.Contains(Operator);
        public bool IsStringOperator => AzureTableHelper.StringOperators.Contains(Operator);

        public override string ToString()
        {
            return String.Join(" ", Left, Operator, Right);
        }

        public static string CreateBuildInCondition(IEnumerable<Condition> conditions) => AzureTableHelper.AggregateCondition(TableOperators.And, conditions.Where(c => c.IsBuiltInOperator).Select(c => c.ToString()));

        public static List<Condition> CreateConditions(string queryString)
        {
            var conditions = new List<Condition>();
            foreach (var clause in queryString.Split(new[] { " and " }, StringSplitOptions.RemoveEmptyEntries).Select(s => s.Trim()))
            {
                // separate the conditions supported by table storage from those that we would apply ourselves
                var condition = new Condition(
                    ClauseRegex.Match(clause).Groups[LeftGroup].Value,
                    ClauseRegex.Match(clause).Groups[OperatorGroup].Value,
                    ClauseRegex.Match(clause).Groups[RightGroup].Value);

                conditions.Add(condition);
            }
            return conditions;
        }

        /// <summary>
        /// Filters records for conditions not built into table storage
        /// </summary>
        /// <param name="conditions">The conditions</param>
        /// <param name="records">The records to filter</param>
        public static void FilterRecords<T>(IEnumerable<Condition> conditions, List<T> records) where T : TransactionValue
        {
            // apply the string constraints after the fact
            foreach (var stringCondition in conditions.Where(c => c.IsStringOperator))
            {
                if (stringCondition.Left == nameof(TransactionTable.Description))
                {
                    switch (stringCondition.Operator)
                    {
                        case AzureTableHelper.StringComparisons.StartsWith:
                            // get rid of everything that doesn't start with...
                            records.RemoveAll(r => !r.Description.StartsWith(stringCondition.Right, StringComparison.InvariantCultureIgnoreCase));
                            break;
                        case AzureTableHelper.StringComparisons.Contains:
                            // get rid of everything that doesn't contain...
                            records.RemoveAll(r => r.Description.IndexOf(stringCondition.Right, StringComparison.InvariantCultureIgnoreCase) == -1);
                            break;
                        case AzureTableHelper.StringComparisons.EndsWith:
                            // get rid of everything that doesn't end with...
                            records.RemoveAll(r => !r.Description.EndsWith(stringCondition.Right, StringComparison.InvariantCultureIgnoreCase));
                            break;
                        default:
                            throw new InvalidOperationException("Invalid string operator");
                    }
                }
            }
        }
    }
}