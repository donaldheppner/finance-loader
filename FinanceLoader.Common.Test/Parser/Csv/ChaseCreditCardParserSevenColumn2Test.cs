using System;
using FinanceLoader.Common.Parser;
using FinanceLoader.Common.Parser.Csv;
using FluentAssertions;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace FinanceLoader.Common.Test.Parser.Csv
{
    [TestClass]
    public class ChaseCreditCardParserSevenColumn2Test
    {
        // ReSharper disable StringLiteralTypo
        public static readonly string[] FileLines =
        {
            "Transaction Date,Post Date,Description,Category,Type,Amount,Memo",
            "11/21/2020,11/23/2020,CARTER'S #956,Shopping,Sale,-46.09,",
            "11/22/2020,11/23/2020,PUBLIX #1466,Groceries,Sale,-41.74,",
            "11/22/2020,11/23/2020,PUBLIX #1466,Groceries,Sale,1.22,",
            "11/22/2020,11/23/2020,COSTCO WHSE #1206,Shopping,Sale,-76.44,"
        };
        // ReSharper restore StringLiteralTypo

        private static readonly string File = string.Join(Environment.NewLine, FileLines);

        [TestMethod]
        public void TryParse_AmericanExpressTransactions_MatchFormat()
        {
            var parser = new ChaseCreditCardParserSevenColumn2();
            parser.MatchFormat(FileLines[0], FileLines[1]).Should().BeTrue();
        }

        [TestMethod]
        public void TryParse_ChaseTransactions_ParseDebitLine()
        {
            var parser = new ChaseCreditCardParserSevenColumn2();
            var transaction = parser.ParseTransaction(FileLines[1]);
            transaction.TransactionDate.Should().Be(ParserUtil.GetDate(new DateTime(2020, 11, 21)));
            transaction.Description.Should().Be("CARTER'S #956");
            transaction.Debit.Should().Be(46.09m);
            transaction.Credit.Should().BeNull();
            transaction.Balance.Should().BeNull();
            transaction.Source.Should().Be(parser.Source);
            transaction.Raw.Should().Be(FileLines[1]);
        }

        public void TryParse_ChaseTransactions_ParseCreditLine()
        {
            var parser = new ChaseCreditCardParserSevenColumn2();
            var transaction = parser.ParseTransaction(FileLines[3]);
            transaction.TransactionDate.Should().Be(ParserUtil.GetDate(new DateTime(2020, 11, 22)));
            transaction.Description.Should().Be("PUBLIX #1466");
            transaction.Debit.Should().BeNull();
            transaction.Credit.Should().Be(1.22m);
            transaction.Balance.Should().BeNull();
            transaction.Source.Should().Be(parser.Source);
            transaction.Raw.Should().Be(FileLines[1]);
        }
    }
}
