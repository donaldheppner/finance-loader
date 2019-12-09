using System;
using System.IO;
using System.Linq;
using System.Xml.Linq;
using System.Text;
using FinanceLoader.Common.Parser;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using FluentAssertions;

namespace FinanceLoader.Common.Test.Parser
{
    [TestClass]
    public class RevolutParserTest
    {
        public static readonly string RevolutTransactions = "Completed Date ; Description ; Paid Out (USD) ; Paid In (USD) ; Exchange Out; Exchange In; Balance (USD); Category; Notes" + Environment.NewLine +
            "Oct 16, 2019 ; Sbb Cff Ffs Mobile Tic FX Rate US$1 = Fr0.9966 ; 3.42 ;  ;  CHF 3.40 ;  ; 298.18; transport; " + Environment.NewLine +
            "Oct 16, 2019 ; Sbb Cff Ffs Mobile Tic FX Rate US$1 = Fr0.9976 ; 3.41 ;  ;  CHF 3.40 ;  ; 301.60; transport; " + Environment.NewLine +
            "Oct 14, 2019 ; Top-Up by *2457  ;  ; 300.00 ;  ;  ; 305.01; general; " + Environment.NewLine +
            "Oct 13, 2019 ; Premium plan fee  ; 94.99 ;  ;  ;  ; 5.01; general; " + Environment.NewLine +
            "Oct 13, 2019 ; Top-Up by *2457  ;  ; 100.00 ;  ;  ; 100.00; general; " + Environment.NewLine;

        [TestMethod]
        public void TryParse_RevolutTransactions_Parse()
        {
            using (var stream = TestUtil.GetStream(RevolutTransactions))
            {
                var parser = new RevolutParser();
                parser.TryParse(stream, out var transactionEnumerator);
                transactionEnumerator.Should().NotBeNull();
                var transactions = transactionEnumerator.ToArray();
                transactions.Length.Should().Be(5);

                transactions[0].TransactionDate.Should().Be(ParserUtil.GetDate(new DateTime(2019, 10, 16)));
                transactions[0].Description.Should().Be("Sbb Cff Ffs Mobile Tic FX Rate US$1 = Fr0.9966");
                transactions[0].Debit.Should().Be(3.42m);
                transactions[0].Credit.Should().BeNull();
                transactions[0].Balance.Should().Be(298.18m);
                transactions[0].Source.Should().Be("Revolut");
                transactions[0].Raw.Should().Be("Oct 16, 2019 ; Sbb Cff Ffs Mobile Tic FX Rate US$1 = Fr0.9966 ; 3.42 ;  ;  CHF 3.40 ;  ; 298.18; transport; ");

                transactions[4].TransactionDate.Should().Be(ParserUtil.GetDate(new DateTime(2019, 10, 13)));
                transactions[4].Description.Should().Be("Top-Up by *2457");
                transactions[4].Debit.Should().BeNull();
                transactions[4].Credit.Should().Be(100.00m);
                transactions[4].Balance.Should().Be(100.00m);
                transactions[4].Source.Should().Be("Revolut");
                transactions[4].Raw.Should().Be("Oct 13, 2019 ; Top-Up by *2457  ;  ; 100.00 ;  ;  ; 100.00; general; ");
            }
        }
    }
}
