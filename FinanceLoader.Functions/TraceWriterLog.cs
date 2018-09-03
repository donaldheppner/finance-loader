using System;
using FinanceLoader.Common;
using Microsoft.Azure.WebJobs.Host;

namespace FinanceLoader.Functions
{
    class TraceWriterLog : ILog
    {
        private readonly TraceWriter _writer;

        public TraceWriterLog(TraceWriter writer)
        {
            _writer = writer;
        }

        public void Error(string message, Exception ex = null, string source = null)
        {
            _writer.Error(message, ex, source);
        }

        public void Flush()
        {
            _writer.Flush();
        }

        public void Info(string message, string source = null)
        {
            _writer.Info(message, source);
        }

        public void Verbose(string message, string source = null)
        {
            _writer.Verbose(message, source);
        }

        public void Warning(string message, string source = null)
        {
            _writer.Warning(message, source);
        }
    }
}
