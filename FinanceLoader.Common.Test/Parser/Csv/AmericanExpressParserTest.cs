using System;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using FinanceLoader.Common.Parser.Csv;
using FluentAssertions;
using FinanceLoader.Common.Parser;

namespace FinanceLoader.Common.Test.Parser.Csv
{
    [TestClass]
    public class AmericanExpressParserTest
    {
        public static readonly string DebitLine = "11/20/2019  Wed,,\"COURTYARD 1ZS - GERMANTOWN, TN\",\"Donald Heppner\",\"XXXX-XXXXXX-61004\",,,202.38,,,,,,,,";
        public static readonly string CreditLine = "10/31/2019  Thu,,\"GDXF:0002 $250 Statement Credit\",\"Donald Heppner\",\"XXXX-XXXXXX-61004\",,,-250.00,,,,,,,,";

        static readonly string Transactions = DebitLine + Environment.NewLine +
            CreditLine + Environment.NewLine +
            "11/20/2019  Wed,,\"HARTSFIELD ATL ARP PANDA 1248 - ATLANTA, GA\",\"Donald Heppner\",\"XXXX-XXXXXX-61004\",,,8.96,,,,,,,," + Environment.NewLine +
            "11/15/2019  Fri,,\"KEY BRIDGE - ARLINGTON, VA\",\"Donald Heppner\",\"XXXX-XXXXXX-61004\",,,265.01,,,,,,,," + Environment.NewLine +
            "11/14/2019  Thu,,\"GOOD STUFF BURGERS 650000009399232 - ARLINGTON, VA\",\"Donald Heppner\",\"XXXX-XXXXXX-61004\",,,15.24,,,,,,,," + Environment.NewLine +
            "11/13/2019  Wed,,\"VANTAGE PT REST ROSSLYN - ARLINGTON, VA\",\"Donald Heppner\",\"XXXX-XXXXXX-61004\",,,15.20,,,,,,,," + Environment.NewLine;

        [TestMethod]
        public void TryParse_AmericanExpressTransactions_MatchFormat()
        {
            var parser = new AmericanExpressParser();
            parser.MatchFormat(DebitLine, CreditLine).Should().BeTrue();
        }

        [TestMethod]
        public void TryParse_AmericanExpressTransactions_ParseDebit()
        {
            var parser = new AmericanExpressParser();
            var transaction = parser.ParseTransaction(DebitLine);
            transaction.TransactionDate.Should().Be(ParserUtil.GetDate(new DateTime(2019, 11, 20)));
            transaction.Description.Should().Be("COURTYARD 1ZS - GERMANTOWN, TN");
            transaction.Debit.Should().Be(202.38m);
            transaction.Credit.Should().BeNull();
            transaction.Balance.Should().BeNull();
            transaction.Source.Should().Be(parser.Source);
            transaction.Raw.Should().Be(DebitLine);
        }

        [TestMethod]
        public void TryParse_AmericanExpressTransactions_ParseCredit()
        {
            var parser = new AmericanExpressParser();
            var transaction = parser.ParseTransaction(CreditLine);
            transaction.TransactionDate.Should().Be(ParserUtil.GetDate(new DateTime(2019, 10, 31)));
            transaction.Description.Should().Be("GDXF:0002 $250 Statement Credit");
            transaction.Debit.Should().BeNull();
            transaction.Credit.Should().Be(250m);
            transaction.Balance.Should().BeNull();
            transaction.Source.Should().Be(parser.Source);
            transaction.Raw.Should().Be(CreditLine);
        }
    }
}
