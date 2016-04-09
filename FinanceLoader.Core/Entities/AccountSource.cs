using System.ComponentModel.DataAnnotations.Schema;

namespace FinanceLoader.Core.Entities
{
    [Table("AccountSource")]
    public class AccountSource
    {
        public int Id { get; set; }
        public string Source { get; set; }
    }
}
