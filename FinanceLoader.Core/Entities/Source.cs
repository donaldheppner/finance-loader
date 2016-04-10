using System.ComponentModel.DataAnnotations.Schema;

namespace FinanceLoader.Core.Entities
{
    [Table("Source")]
    public class Source
    {
        public int SourceId { get; set; }
        public string Name { get; set; }

        public override string ToString()
        {
            return Name;
        }
    }
}
