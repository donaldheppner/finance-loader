using System;
using FinanceLoader.Common.Parser.Csv;
using FluentAssertions;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace FinanceLoader.Common.Test.Parser.Csv
{
    [TestClass]
    public class CsvParserFactoryTest
    {
        [TestMethod]
        public void GetParser_AmericanExpressParser_Returned()
        {
            CsvParserFactory.GetParser(AmericanExpressParserTest.CreditLine, AmericanExpressParserTest.DebitLine).Should().BeOfType<AmericanExpressParser>();
        }

        [TestMethod]
        public void GetParser_AllyBankParser_Returned()
        {
            CsvParserFactory.GetParser(AllyBankParserTest.HeaderLine, AmericanExpressParserTest.CreditLine).Should().BeOfType<AllyBankParser>();
        }
    }
}
