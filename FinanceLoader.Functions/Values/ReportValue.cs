using System;
using Newtonsoft.Json;

namespace FinanceLoader.Functions.Values
{
    public class ReportValue
    {
        public ReportValue() { }

        public ReportValue(string reportId, DateTime date)
        {
            ReportId = reportId;
            Date = date;
        }

        [JsonProperty("id")]
        public string ReportId { get; set; }

        [JsonProperty("date")]
        public DateTime Date { get; set; }
    }
}
