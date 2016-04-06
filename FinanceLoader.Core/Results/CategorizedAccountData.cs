using System.Collections.Generic;
using FinanceLoader.Core.Entities;

namespace FinanceLoader.Core.Results
{
    public class CategorizedAccountData : AccountData
    {
        public CategorizedAccountData(AccountData data) : base(data)
        {
            Tags = new List<string>();
        }

        public string Category { get; set; }
        public IList<string> Tags { get; private set; }

        public bool IsDeleted { get; set; }
    }
}
