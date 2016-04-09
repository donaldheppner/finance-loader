using System.ComponentModel.DataAnnotations.Schema;

namespace FinanceLoader.Core.Entities
{
    [Table("AccountTag")]
    public class AccountTag
    {
        public int Id { get; set; }
        public string Tag { get; set; }
    }
}
