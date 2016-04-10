using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Newtonsoft.Json;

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
        [JsonIgnore]
        public int TransactionId { get; set; }

        [Column(TypeName = "Date")]
        [JsonProperty("transactionDate")]
        public DateTime TransactionDate { get; set; }

        [JsonProperty("description")]
        public string Description { get; set; }

        [JsonProperty("debit")]
        public decimal Debit { get; set; }

        [JsonProperty("credit")]
        public decimal Credit { get; set; }

        [JsonProperty("balance")]
        public decimal Balance { get; set; }

        [JsonProperty("source")]
        public Source Source { get; set; }

        [JsonProperty("category")]
        public Category Category { get; set; }

        [JsonProperty("categoryOverride")]
        public Category CategoryOverride { get; set; }

        [JsonProperty("tags")]
        public ICollection<Tag> Tags { get; set; }

        [JsonProperty("isDeleted")]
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
