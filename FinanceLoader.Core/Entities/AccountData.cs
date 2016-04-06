using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace FinanceLoader.Core.Entities
{
    [Table("AccountData")]
    public class AccountData
    {
        public AccountData()
        {
        }

        protected AccountData(AccountData data)
        {
            Id = data.Id;
            TransactionDate = data.TransactionDate;
            Description = data.Description;
            Debit = data.Debit;
            Credit = data.Credit;
            Balance = data.Balance;
            Source = data.Source;
        }

        [Key]
        public int Id { get; set; }

        [Column(TypeName="Date")]
        public DateTime TransactionDate { get; set; }
        public string Description { get; set; }
        public decimal Debit { get; set; }
        public decimal Credit { get; set; }
        public decimal Balance { get; set; }

        public AccountDataSource Source { get; set; }

        public class DuplicateComparer : IEqualityComparer<AccountData>
        {
            public bool Equals(AccountData x, AccountData y)
            {
                return
                    x.TransactionDate == y.TransactionDate &&
                    x.Description == y.Description &&
                    x.Balance == y.Balance &&
                    x.Debit == y.Debit &&
                    x.Credit == y.Credit;
            }

            public int GetHashCode(AccountData data)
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
