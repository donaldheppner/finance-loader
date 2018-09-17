using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace FinanceLoader.Common
{
    public static class CsvUtil
    {
        public static string[] ParseLine(string line)
        {
            var result = new List<string>();
            bool inQuote = false;

            var value = new StringBuilder();
            foreach (char c in line)
            {
                switch (c)
                {
                    case '"':
                        if (!inQuote)
                        {
                            inQuote = true;
                            if (value.Length > 0) value.Append(c); // double-double-quotes escape double-quotes
                        }
                        else
                        {
                            inQuote = false;
                        }
                        break;
                    case ',':
                        if (inQuote)
                        {
                            value.Append(c);
                        }
                        else
                        {
                            // we hit an unquoted comma, capture value
                            result.Add(value.ToString());
                            value.Clear();  // reset for the next value
                        }
                        break;
                    default:
                        value.Append(c);
                        break;
                }
            }

            // last value
            result.Add(value.ToString());
            return result.ToArray();
        }

        public static string WriteLine(params string[] values)
        {
            for (int i = 0; i < values.Length; i++)
            {
                if (values[i] != null  && values[i].Contains(','))
                {
                    values[i] = $"\"{values[i]}\"";
                }
            }

            return string.Join(",", values);
        }
    }
}
