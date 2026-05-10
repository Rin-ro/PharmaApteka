using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PharmaApteka.Api.Data;
using AptekaLib;

namespace PharmaApteka.Api.Controllers
{
    [Route("api/notifications")]
    [ApiController]
    public class NotificationsController : ControllerBase
    {
        private readonly AppDbContext _db;
        public NotificationsController(AppDbContext db) => _db = db;

        [HttpGet("user/{userId}")]
        public async Task<ActionResult<IEnumerable<Notification>>> GetUserNotifications(
            int userId, [FromQuery] bool? unreadOnly)
        {
            var query = _db.Notifications.Where(n => n.UserId == userId);
            if (unreadOnly == true) query = query.Where(n => !n.IsRead);
            return Ok(await query.OrderByDescending(n => n.CreatedDate).ToListAsync());
        }

        [HttpPut("{id}/read")]
        public async Task<IActionResult> MarkAsRead(int id)
        {
            var n = await _db.Notifications.FindAsync(id);
            if (n == null) return NotFound();
            n.IsRead = true;
            await _db.SaveChangesAsync();
            return NoContent();
        }

        [HttpPut("{id}/unread")]
        public async Task<IActionResult> MarkAsUnread(int id)
        {
            var n = await _db.Notifications.FindAsync(id);
            if (n == null) return NotFound();
            n.IsRead = false;
            await _db.SaveChangesAsync();
            return NoContent();
        }

        [HttpPut("user/{userId}/read-all")]
        public async Task<IActionResult> MarkAllAsRead(int userId)
        {
            var list = await _db.Notifications.Where(n => n.UserId == userId && !n.IsRead).ToListAsync();
            foreach (var n in list) n.IsRead = true;
            await _db.SaveChangesAsync();
            return NoContent();
        }

        [HttpGet("user/{userId}/unread")]
        public async Task<ActionResult<IEnumerable<Notification>>> GetUnread(int userId)
        {
            return Ok(await _db.Notifications.Where(n => n.UserId == userId && !n.IsRead)
                .OrderByDescending(n => n.CreatedDate).ToListAsync());
        }

        [HttpPost]
        public async Task<ActionResult<Notification>> Create([FromBody] Notification notif)
        {
            _db.Notifications.Add(notif);
            await _db.SaveChangesAsync();
            return CreatedAtAction(nameof(GetUserNotifications), new { userId = notif.UserId }, notif);
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> Update(int id, [FromBody] Notification notif)
        {
            if (id != notif.Id) return BadRequest(new { error = "Несоответствие ID" });
            _db.Entry(notif).State = EntityState.Modified;
            await _db.SaveChangesAsync();
            return NoContent();
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(int id)
        {
            var n = await _db.Notifications.FindAsync(id);
            if (n == null) return NotFound(new { error = "Уведомление не найдено" });
            _db.Notifications.Remove(n);
            await _db.SaveChangesAsync();
            return NoContent();
        }

        [HttpDelete("user/{userId}/clear-read")]
        public async Task<IActionResult> ClearRead(int userId)
        {
            var list = await _db.Notifications.Where(n => n.UserId == userId && n.IsRead).ToListAsync();
            _db.Notifications.RemoveRange(list);
            await _db.SaveChangesAsync();
            return NoContent();
        }
    }
}