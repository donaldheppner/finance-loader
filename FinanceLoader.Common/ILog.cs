using System;

namespace FinanceLoader.Common
{
    public interface ILog
    {
        void Error(string message, Exception ex = null, string source = null);
        void Flush();
        void Info(string message, string source = null);
        void Verbose(string message, string source = null);
        void Warning(string message, string source = null);
    }
}
