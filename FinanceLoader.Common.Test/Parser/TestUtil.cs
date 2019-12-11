using System.IO;
using System.Text;

namespace FinanceLoader.Common.Test.Parser
{
    internal static class TestUtil
    {
        internal static Stream GetStream(string str) => new MemoryStream(Encoding.Default.GetBytes(str));
    }
}
