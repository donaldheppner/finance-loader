using FinanceLoader.Core.Results;

namespace FinanceLoader.Core.Rules
{
    internal class TagAction : IAction
    {
        private readonly string[] _tags;

        public TagAction(params string[] tags)
        {
            _tags = tags;
        }

        public void ApplyAction(int index, CategorizedAccountData[] data)
        {
            foreach (var tag in _tags)
            {
                data[index].Tags.Add(tag);
            }
        }
    }
}
