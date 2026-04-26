using System;
using FinanceLoader.Common;
using Microsoft.Extensions.Logging;

namespace FinanceLoader.Functions
{
    /// <summary>
    /// Adapts an <see cref="ILogger"/> to the <see cref="ILog"/> interface used by the Common library.
    /// Originally wrapped Functions v1 <c>TraceWriter</c>; renamed contents but kept type name to minimize churn.
    /// </summary>
    internal class TraceWriterLog : ILog
    {
        private readonly ILogger _logger;

        public TraceWriterLog(ILogger logger)
        {
            _logger = logger;
        }

        public void Error(string message, Exception ex = null, string source = null) =>
            _logger.LogError(ex, "{Message}", message);

        public void Flush() { }

        public void Info(string message, string source = null) =>
            _logger.LogInformation("{Message}", message);

        public void Verbose(string message, string source = null) =>
            _logger.LogDebug("{Message}", message);

        public void Warning(string message, string source = null) =>
            _logger.LogWarning("{Message}", message);
    }
}
