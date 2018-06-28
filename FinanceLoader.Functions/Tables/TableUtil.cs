using Newtonsoft.Json;

namespace FinanceLoader.Functions.Tables
{
    internal static class TableUtil
    {
        public static string ToJsonString(object value)
        {
            return value == null ? null : JsonConvert.SerializeObject(value, new JsonSerializerSettings { NullValueHandling = NullValueHandling.Ignore });
        }

        public static T FromJsonString<T>(string value) where T : class
        {
            return value == null ? null : JsonConvert.DeserializeObject<T>(value);
        }
    }
}
