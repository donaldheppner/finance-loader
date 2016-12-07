using System;
using System.Collections.Generic;
using FinanceLoader.Core.Entities;

namespace FinanceLoader.Core.Parser
{
    public class AggregateParser : IParser
    {
        // ReSharper disable once InconsistentNaming
        private static readonly Lazy<AggregateParser> _instance =
            new Lazy<AggregateParser>(
                () => new AggregateParser(
                    new PncExportParser(),
                    new TdCreditCardParser(),
                    new WellsFargoParser(),
                    new CapitalOneCreditCardParser(),
                    new ChaseCreditCardParser()));

        public static IParser Instance => _instance.Value;

        private readonly List<IParser> _sources;

        public AggregateParser(params IParser[] sources)
        {
            _sources = new List<IParser>(sources);
        }

        private IParser FindSource(string[][] data)
        {
            IParser matchedSource = null;
            foreach (var source in _sources)
            {
                if (source.MatchFormat(data))
                {
                    if (matchedSource == null)
                    {
                        matchedSource = source;
                    }
                    else
                    {
                        throw new InvalidOperationException("Data matches multiple sources");
                    }
                }
            }

            return matchedSource;
        }

        public string Source => "Aggregate";

        public bool MatchFormat(string[][] data)
        {
            return FindSource(data) != null;
        }

        public Transaction[] LoadAccountData(string[][] data)
        {
            Transaction[] result;

            IParser matchedSource = FindSource(data);
            if (matchedSource != null)
            {
                result = matchedSource.LoadAccountData(data);
            }
            else
            {
                throw new InvalidOperationException("No sources match data provided");
            }

            return result;
        }
    }
}
