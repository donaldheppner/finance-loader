using System.Linq;
using FinanceLoader.Core.Entities;

namespace FinanceLoader.Core.Rules
{
    internal class TagAction : IAction
    {
        private readonly string[] _tags;

        public TagAction(params string[] tags)
        {
            _tags = tags;
        }

        public void ApplyAction(int index, Transaction[] data)
        {
            foreach (var tag in _tags)
            {
                if (!data[index].Tags.Any(t => t.Name == tag))
                {
                    data[index].Tags.Add(new Tag { Name = tag });
                }
            }
        }
    }
}
