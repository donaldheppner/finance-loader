using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;

namespace FinanceLoader.Core.Entities
{
    [Table("Tag")]
    public class Tag
    {
        public int TagId { get; set; }
        public string Name { get; set; }

        public virtual ICollection<Transaction> Transactions { get; set; }

        public override string ToString()
        {
            return Name;
        }
    }
}
