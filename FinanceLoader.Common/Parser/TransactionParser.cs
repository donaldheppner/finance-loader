using System;
using FinanceLoader.Common.Values;
using Newtonsoft.Json;
using System.Collections.Generic;
using System.IO;

namespace FinanceLoader.Common.Parser
{
    internal class TransactionParser : IParser
    {
        public bool TryParse(Stream data, out IEnumerable<TransactionValue> transactions)
        {
            var serializer = JsonSerializer.Create();
            var textReader = new StreamReader(data);
            var jsonReader = new JsonTextReader(textReader);

            try
            {
                transactions = serializer.Deserialize<List<TransactionValue>>(jsonReader);
                return true;
            }
            catch (JsonException)
            {
                transactions = null;
                return false;
            }
        }
    }
}
