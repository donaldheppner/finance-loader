using System;
using FinanceLoader.Common.Parser;
using FinanceLoader.Common.Parser.Csv;
using FluentAssertions;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace FinanceLoader.Common.Test.Parser.Csv
{
    [TestClass]
    public class AllyBankParserTest
    {
        public const string HeaderLine = "Date, Time, Amount, Type, Description";
        public const string CreditLine = "2019-12-03,00:17:33,63.22,Deposit,Interest Paid";
        public const string DebitLine = "2019-12-02,06:39:55,-2000.00,Withdrawal,BETTERMENT SEC TRANSFER";

        public static readonly string AllyTransactions = HeaderLine + Environment.NewLine +
            CreditLine + Environment.NewLine +
            DebitLine + Environment.NewLine +
            "2019-12-02,06:24:50,1750.00,Deposit,Requested transfer from DONALD HEPPNER Ally Bank Transfer" + Environment.NewLine +
            "2019-11-13,05:35:33,20000.00,Deposit,Requested transfer from DONALD HEPPNER Ally Bank Transfer" + Environment.NewLine +
            "2019-11-04,06:37:19,-2000.00,Withdrawal,BETTERMENT SEC TRANSFER" + Environment.NewLine;


        [TestMethod]
        public void TryParse_AllyBankTransactions_MatchFormat()
        {
            var parser = new AllyBankParser();
            parser.MatchFormat(HeaderLine, CreditLine).Should().BeTrue();
        }

        [TestMethod]
        public void TryParse_AllyBankTransactions_ParseDebit()
        {
            var parser = new AllyBankParser();
            var transaction = parser.ParseTransaction(DebitLine);
            transaction.TransactionDate.Should().Be(ParserUtil.GetDate(new DateTime(2019, 12, 2)));
            transaction.Description.Should().Be("BETTERMENT SEC TRANSFER");
            transaction.Debit.Should().Be(2000m);
            transaction.Credit.Should().BeNull();
            transaction.Balance.Should().BeNull();
            transaction.Source.Should().Be(parser.Source);
            transaction.Raw.Should().Be(DebitLine);
        }

        [TestMethod]
        public void TryParse_AllyBankTransactions_ParseCredit()
        {
            var parser = new AllyBankParser();
            var transaction = parser.ParseTransaction(CreditLine);
            transaction.TransactionDate.Should().Be(ParserUtil.GetDate(new DateTime(2019, 12, 03)));
            transaction.Description.Should().Be("Interest Paid");
            transaction.Debit.Should().BeNull();
            transaction.Credit.Should().Be(63.22m);
            transaction.Balance.Should().BeNull();
            transaction.Source.Should().Be(parser.Source);
            transaction.Raw.Should().Be(CreditLine);
        }
    }
}
