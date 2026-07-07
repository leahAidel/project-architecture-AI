using Microsoft.AspNetCore.Mvc;
using NotificationService.BLL.Interface;
using NotificationService.Models;
using NotificationService.Models.DTO;

namespace NotificationService.Controllers
{
    // Persistence demo only. Not wired into any purchase/business flow yet,
    // and never sends a real email/SMS — it only writes a log record.
    [Route("api/notifications")]
    [ApiController]
    public class NotificationController : ControllerBase
    {
        private readonly INotificationBLL _notificationBLL;

        public NotificationController(INotificationBLL notificationBLL)
        {
            _notificationBLL = notificationBLL;
        }

        [HttpPost("test")]
        public async Task<IActionResult> Test([FromBody] CreateNotificationRequestDTO request)
        {
            var log = await _notificationBLL.CreateTestNotification(request);
            return Ok(ToDto(log));
        }

        [HttpGet]
        public async Task<IActionResult> Get()
        {
            var logs = await _notificationBLL.Get();
            return Ok(logs.Select(ToDto));
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> Get(string id)
        {
            var log = await _notificationBLL.Get(id);

            if (log == null)
                return NotFound();

            return Ok(ToDto(log));
        }

        private static NotificationLogDTO ToDto(NotificationLog log) => new()
        {
            Id = log.Id,
            Type = log.Type,
            Recipient = log.Recipient,
            Subject = log.Subject,
            Message = log.Message,
            CreatedAt = log.CreatedAt,
            Status = log.Status
        };
    }
}
