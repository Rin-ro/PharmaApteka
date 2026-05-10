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
        public async Task<IActionResult> Register([FromBody] UserRegisterRequest req)
        {
            try
            {
                List<User> allUsers = await _db.Users.ToListAsync();
                User foundUser = null;
                foreach (User u in allUsers)
                {
                    if (u.Login == req.Login)
                    {
                        foundUser = u;
                        break;
                    }
                }
                if (foundUser != null)
                { return BadRequest("Этот логин уже занят"); }
                User newUser = new User();
                newUser.Login = req.Login;
                newUser.PasswordHash = req.Password;
                newUser.EmailOrPhone = req.EmailOrPhone;
                newUser.FIO = req.FIO;
                newUser.DateOfCreate = DateTime.Now;
                _db.Users.Add(newUser);
                int result = await _db.SaveChangesAsync();
                if (result > 0)
                { return Ok(new { message = "Регистрация успешна", id = newUser.Id }); }
                else
                { return StatusCode(500, "Не удалось сохранить пользователя"); }
            }
            catch (Exception ex)
            {
                return StatusCode(500, "Ошибка сервера: " + ex.Message);
            }
        }

        [HttpPost("login")]
        public async Task<IActionResult> Login([FromBody] UserLoginRequest req)
        {
            var user = await _db.Users.FirstOrDefaultAsync(u =>
                u.Login == req.Login && u.PasswordHash == req.Password);
            if (user == null)
            {
                return Unauthorized(new { message = "Неверный логин или пароль" });
            }
            var answer = new
            {
                id = user.Id,     
                name = user.FIO,     
                token = "token-" + user.Id 
            };
            return Ok(answer);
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
        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(int id)
        {
            var user = await _db.Users.FindAsync(id);
            if (user == null) return NotFound(new { error = "Пользователь не найден" });
            var hasOrders = await _db.Orders.AnyAsync(o => o.UserId == id);
            if (hasOrders) return BadRequest(new { error = "Нельзя удалить: у пользователя есть заказы" });
            _db.Users.Remove(user);
            await _db.SaveChangesAsync();
            return NoContent();
        }
    }
}