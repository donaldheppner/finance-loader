using System;
using System.Linq;
using FinanceLoader.Common.Parser;
using FluentAssertions;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace FinanceLoader.Common.Test.Parser
{
    [TestClass]
    public class PaserFactoryTest
    {
        [TestMethod]
        public void TryParse_RevolutParser_Returned()
        {
            using (var stream = TestUtil.GetStream(RevolutParserTest.RevolutTransactions))
            {
                ParserFactory.TryParse(stream, out var transactionsEnumerable);
                transactionsEnumerable.Count().Should().Be(5);
            }
        }

        [TestMethod]
        public void TryParse_AllyBankParser_Returned()
        {
            using (var stream = TestUtil.GetStream(RevolutParserTest.RevolutTransactions))
            {
                ParserFactory.TryParse(stream, out var transactionsEnumerable);
                transactionsEnumerable.Count().Should().Be(5);
            }
        }
    }
}
