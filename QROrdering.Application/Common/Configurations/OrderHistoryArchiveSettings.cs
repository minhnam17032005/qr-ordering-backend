namespace QROrdering.Application.Common.Configurations
{
    public class OrderHistoryArchiveSettings
    {
        public const string SectionName = "OrderHistoryArchive";

        public bool Enabled { get; set; } = true;

        public string CronExpression { get; set; } = "0 2 1 * *";

        public int RetentionDays { get; set; } = 90;

        public int BatchSize { get; set; } = 100;

        public string TimeZone { get; set; } = "SE Asia Standard Time";
    }
}