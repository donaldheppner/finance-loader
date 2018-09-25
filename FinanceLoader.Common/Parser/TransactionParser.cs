using System.Collections.Generic;
using System.IO;
using FinanceLoader.Common.Values;
using Newtonsoft.Json;

namespace FinanceLoader.Common.Parser
{
    class TransactionParser : IParser
    {
        public IEnumerable<TransactionValue> Parse(Stream data)
        {
            var serializer = JsonSerializer.Create();
            using(var textReader = new StreamReader(data))
            using (var jsonReader = new JsonTextReader(textReader))
            {
                return serializer.Deserialize<List<TransactionValue>>(jsonReader);
            }
        }

        public bool IsMatch(string filename)
        {
            return filename.EndsWith(".json");
        }
    }
}
