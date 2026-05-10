using AptekaLib;
using Microsoft.AspNetCore.Identity.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PharmaApteka.Api.Data;
using PharmaApteka.Api.Models;

namespace PharmaApteka.Api.Controllers
{
    [Route("api/users")]
    [ApiController]
    public class UsersController : ControllerBase
    {
        private readonly AppDbContext _db;
        public UsersController(AppDbContext db) => _db = db;


        [HttpPost("register")]
        public async Task<ActionResult<User>> Register([FromBody] UserRegisterRequest req) 
        {
            if (await _db.Users.AnyAsync(u => u.Login == req.Login))
                return BadRequest(new { error = "Логин занят" });

            var user = new User
            {
                Login = req.Login,
                PasswordHash = req.Password,
                EmailOrPhone = req.EmailOrPhone,
                FIO = req.FIO,
                DateOfCreate = DateTime.Now
            };
            _db.Users.Add(user);
            await _db.SaveChangesAsync();
            return CreatedAtAction(nameof(GetById), new { id = user.Id }, user);
        }

        [HttpPost("login")]
        public async Task<ActionResult<object>> Login([FromBody] UserLoginRequest req)
        {
            var user = await _db.Users.FirstOrDefaultAsync(u =>
                u.Login == req.Login && u.PasswordHash == req.Password);
            if (user == null)
                return Unauthorized(new { error = "Неверный логин или пароль" });

            return Ok(new { userId = user.Id, token = $"token-{user.Id}", fullName = user.FIO });
        }


        [HttpGet("{id}")]
        public async Task<ActionResult<User>> GetById(int id)
        {
            var user = await _db.Users.FindAsync(id);
            return user == null ? NotFound() : Ok(user);
        }

        [HttpGet("by-contact")]
        public async Task<ActionResult<User>> GetByContact([FromQuery] string value)
        {
            var user = await _db.Users.FirstOrDefaultAsync(u => u.EmailOrPhone == value);
            return user == null ? NotFound() : Ok(user);
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> Update(int id, [FromBody] UpdateUserRequest req)
        {
            var user = await _db.Users.FindAsync(id);
            if (user == null) return NotFound();
            user.FIO = req.FIO ?? user.FIO;
            user.EmailOrPhone = req.EmailOrPhone ?? user.EmailOrPhone;
            if (!string.IsNullOrWhiteSpace(req.Password)) user.PasswordHash = req.Password;
            await _db.SaveChangesAsync();
            return NoContent();
        }

        [HttpGet("{userId}/orders")]
        public async Task<ActionResult<IEnumerable<Order>>> GetUserOrders(int userId) =>
            Ok(await _db.Orders.Where(o => o.UserId == userId).OrderByDescending(o => o.DateOfOrder).ToListAsync());

        [HttpGet("{userId}/notifications")]
        public async Task<ActionResult<IEnumerable<Notification>>> GetNotifications(int userId, [FromQuery] bool? unreadOnly)
        {
            var q = _db.Notifications.Where(n => n.UserId == userId);
            if (unreadOnly == true) q = q.Where(n => !n.IsRead);
            return Ok(await q.OrderByDescending(n => n.CreatedDate).ToListAsync());
        }

        [HttpPut("notifications/{id}/read")]
        public async Task<IActionResult> MarkRead(int id)
        {
            var n = await _db.Notifications.FindAsync(id);
            if (n == null) return NotFound();
            n.IsRead = true;
            await _db.SaveChangesAsync();
            return NoContent();
        }
    }
}