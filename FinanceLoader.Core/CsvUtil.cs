using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Threading.Tasks;

namespace FinanceLoader.Core
{
    public static class CsvUtil
    {
        public static async Task<string[][]> ReadData(Stream stream)
        {
            List<string[]> result = new List<string[]>();

            using (TextReader reader = new StreamReader(stream))
            {
                for (string line = await reader.ReadLineAsync(); line != null; line = await reader.ReadLineAsync())
                {
                    line = line.Trim();
                    if (String.IsNullOrEmpty(line)) continue;   // skip empty lines

                    var parsedLine = new List<string>();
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
                                    if (value.Length > 0) value.Append(c);  // double-double-quotes escape double-quotes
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
                                    parsedLine.Add(value.ToString());
                                    value.Clear();
                                }
                                break;
                            default:
                                value.Append(c);
                                break;
                        }
                    }

                    // last value
                    if (value.Length > 0) parsedLine.Add(value.ToString());
                    result.Add(parsedLine.ToArray());
                }
            }

            return result.ToArray();
        }
    }
}
