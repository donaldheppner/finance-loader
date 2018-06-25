using Newtonsoft.Json;

namespace FinanceLoader.Functions.Values
{
    public class CategoryValue
    {
        [JsonProperty("userId")]
        public string UserId { get; set; }

        [JsonProperty("name")]
        public string Name { get; set; }
    }
}
