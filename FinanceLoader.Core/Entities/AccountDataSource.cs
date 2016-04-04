using System.ComponentModel.DataAnnotations.Schema;

namespace FinanceLoader.Core.Entities
{
    [Table("AccountDataSource")]
    public class AccountDataSource
    {
        public int Id { get; set; }
        public string Source { get; set; }
    }
}
