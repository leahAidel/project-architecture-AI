namespace NotificationService.Models.DTO
{
    public class CreateNotificationRequestDTO
    {
        public string Type { get; set; } = string.Empty;
        public string Recipient { get; set; } = string.Empty;
        public string Subject { get; set; } = string.Empty;
        public string Message { get; set; } = string.Empty;
    }
}
