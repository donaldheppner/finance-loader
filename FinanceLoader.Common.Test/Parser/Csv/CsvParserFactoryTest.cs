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

        [TestMethod]
        public void GetParser_ChaseCreditCardParserSevenColumn2_Returned()
        {
            CsvParserFactory.GetParser(ChaseCreditCardParserSevenColumn2Test.FileLines[0], ChaseCreditCardParserSevenColumn2Test.FileLines[1]).Should().BeOfType<ChaseCreditCardParserSevenColumn2>();
        }
    }
}
