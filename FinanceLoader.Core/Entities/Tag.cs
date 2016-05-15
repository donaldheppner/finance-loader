using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;
using Newtonsoft.Json;

namespace FinanceLoader.Core.Entities
{
    [Table("Tag")]
    public class Tag
    {
        [JsonIgnore]
        public int TagId { get; set; }

        [JsonProperty("name")]
        public string Name { get; set; }

        [JsonIgnore]
        public virtual ICollection<Transaction> Transactions { get; set; }

        public override string ToString()
        {
            return Name;
        }

        /// <summary>
        /// Compares loaded values to identify duplicate tags
        /// </summary>
        public class DuplicateComparer : IEqualityComparer<Tag>
        {
            public bool Equals(Tag x, Tag y)
            {
                return string.Compare(x.Name, y.Name, StringComparison.OrdinalIgnoreCase) == 0;
            }

            public int GetHashCode(Tag obj)
            {
                return obj.Name.GetHashCode();
            }
        }
    }
}
