using System.Net.Http;
using System.Text;
using Newtonsoft.Json;

namespace FinanceLoader.Functions
{
    internal static class JsonUtil
    {
        public static string ToJsonString(object value)
        {
            return value == null ? null : JsonConvert.SerializeObject(value, new JsonSerializerSettings { NullValueHandling = NullValueHandling.Ignore });
        }

        public static T FromJsonString<T>(string value) where T : class
        {
            return value == null ? null : JsonConvert.DeserializeObject<T>(value);
        }

        public static StringContent ToJsonContent(object value)
        {
            return value == null ? null : new StringContent(ToJsonString(value), Encoding.UTF8, "application/json");
        }
    }
}
