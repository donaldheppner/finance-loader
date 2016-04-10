using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace FinanceLoader.Core.Entities
{
    [Table("Transaction")]
    public class Transaction
    {
        public Transaction()
        {
            Tags = new List<Tag>();
        }

        [Key]
        public int TransactionId { get; set; }

        [Column(TypeName = "Date")]
        public DateTime TransactionDate { get; set; }
        public string Description { get; set; }
        public decimal Debit { get; set; }
        public decimal Credit { get; set; }
        public decimal Balance { get; set; }

        public Source Source { get; set; }

        public Category Category { get; set; }
        public Category CategoryOverride { get; set; }

        public ICollection<Tag> Tags { get; set; }

        public bool IsDeleted { get; set; }

        public override string ToString()
        {
            return $"{TransactionDate.ToString("yyyy-MM-dd")}: {Description}: {(Debit > 0 ? -Debit : Credit)}";
        }

        /// <summary>
        /// Compares loaded values to identify duplicate records
        /// </summary>
        public class DuplicateComparer : IEqualityComparer<Transaction>
        {
            public bool Equals(Transaction x, Transaction y)
            {
                return
                    x.TransactionDate == y.TransactionDate &&
                    x.Description == y.Description &&
                    x.Balance == y.Balance &&
                    x.Debit == y.Debit &&
                    x.Credit == y.Credit;
            }

            public int GetHashCode(Transaction data)
            {
                return new
                {
                    data.TransactionDate,
                    data.Description,
                    data.Balance,
                    data.Debit,
                    data.Credit
                }.GetHashCode();
            }
        }
    }
}
