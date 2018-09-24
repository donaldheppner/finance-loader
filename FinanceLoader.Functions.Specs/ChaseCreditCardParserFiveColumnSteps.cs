using System;
using System.Globalization;
using FinanceLoader.Common.Parser;
using FinanceLoader.Common.Parser.Csv;
using FinanceLoader.Common.Values;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using TechTalk.SpecFlow;

namespace FinanceLoader.Functions.Specs
{
    [Binding]
    public class ChaseCreditCardParserFiveColumnSteps
    {
        private static readonly DateTime DefaultDateTime = DateTime.Now;
        private const string DefaultDescription = "description";
        private const decimal DefaultCredit = 0;
        private const decimal DefaultDebit = 0;
        private const decimal DefaultBalance = 0;

        private static class Keys
        {
            public const string Parser = nameof(Parser);
            public const string Value = nameof(Value);
            public const string ExpectedValue = nameof(ExpectedValue);
            public const string Record = nameof(Value);
            public const string Date = nameof(Date);
            public const string Description = nameof(Description);
            public const string Credit = nameof(Credit);
            public const string Debit = nameof(Debit);
            public const string Balance = nameof(Balance);
        }

        public static ScenarioContext C => ScenarioContext.Current;

        public static string FormatDate(DateTime date)
        {
            return date.ToString(@"MM/dd/yyyy", CultureInfo.InvariantCulture);
        }

        /// <summary>
        /// Builds the record and expected value from the input parameters received so far
        /// </summary>
        /// <returns>The line to be parsed</returns>
        public static string BuildRecord()
        {
            string date;
            if (C.TryGetValue(Keys.Date, out DateTime transDate))
            {
                date = FormatDate(transDate);
            }
            else
            {
                date = FormatDate(DefaultDateTime);
                transDate = DefaultDateTime;
            }

            decimal amount = -DefaultDebit;
            if (C.TryGetValue(Keys.Debit, out decimal debit))
            {
                amount = -debit;
            }
            else
            {
                debit = DefaultDebit;
            }

            if (C.TryGetValue(Keys.Credit, out decimal credit))
            {
                amount = credit;
            }
            else
            {
                credit = DefaultCredit;
            }

            if (!C.TryGetValue(Keys.Description, out string description)) description = DefaultDescription;

            C[Keys.Record] = string.Join(",", "Sale", date, date, description, amount.ToString("#.00"));
            C[Keys.ExpectedValue] = new TransactionValue
            {
                TransactionDate = ParserUtil.GetDate(transDate),
                Description = description,
                Credit = credit,
                Debit = debit
            };

            return (string)C[Keys.Record];
        }

        public void AssertEqual(TransactionValue expected, TransactionValue actual)
        {
            Assert.AreEqual(expected.TransactionDate, actual.TransactionDate);
            Assert.AreEqual(expected.Description, actual.Description);
            Assert.AreEqual(expected.Credit, actual.Credit);
            Assert.AreEqual(expected.Debit, actual.Debit);
        }

        [Given(@"I have a chase transaction")]
        public void GivenIHaveAChaseTransaction()
        {
            ScenarioContext.Current[Keys.Parser] = new ChaseCreditCardParserFiveColumn();
        }

        [Given(@"the description is ""(.*)""")]
        public void GivenTheDescriptionIs(string description)
        {
            ScenarioContext.Current[Keys.Description] = description;
        }

        [Given(@"the debit is (.*)")]
        public void GivenTheDebitIs(decimal debit)
        {
            ScenarioContext.Current[Keys.Debit] = debit;
        }

        [Given(@"the credit is (.*)")]
        public void GivenTheCrditIs(decimal credit)
        {
            ScenarioContext.Current[Keys.Credit] = credit;
        }

        [When(@"I parse the transaction")]
        public void WhenIParseTheTransaction()
        {
            string line = BuildRecord();

            ICsvParser parser = (ICsvParser)C[Keys.Parser];
            C[Keys.Value] = parser.ParseTransaction(line);
        }

        [Then(@"I get a transaction whose values match")]
        public void ThenIGetATransactionWhoseValuesMatch()
        {
            AssertEqual((TransactionValue)C[Keys.ExpectedValue], (TransactionValue)C[Keys.Value]);
        }
    }
}
