using System;
using System.Linq;

namespace FinanceLoader.Common.Rules
{
    internal class TagAction : IAction
    {
        private readonly string[] _tags;

        public TagAction(params string[] tags)
        {
            _tags = tags;
        }

        public void ApplyAction(Transaction transaction)
        {
            foreach (var tag in _tags)
            {
                if (Enumerable.All<string>(transaction.Tags, t => string.Compare(t, tag, StringComparison.InvariantCultureIgnoreCase) != 0))
                {
                    transaction.Tags.Add(tag);
                }
            }
        }
    }
}
