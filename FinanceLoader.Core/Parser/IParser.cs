using FinanceLoader.Core.Entities;

namespace FinanceLoader.Core.Parser
{
    public interface IParser
    {
        string Source { get; }

        bool MatchFormat(string[][] data);

        /// <summary>
        /// 
        /// </summary>
        /// <param name="data"></param>
        /// <returns></returns>
        /// <exception cref="System.FormatException">Data elements don't match expected format.</exception>
        AccountData[] LoadAccountData(string[][] data);
    }
}
