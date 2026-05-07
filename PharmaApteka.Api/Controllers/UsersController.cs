using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PharmaApteka.Api.Data;
using AptekaLib;

namespace PharmaApteka.Api.Controllers
{
    [Route("api/users")]
    [ApiController]
    public class UsersController : ControllerBase
    {
        private readonly AppDbContext _db;
        public UsersController(AppDbContext db) => _db = db;

        // POST: api/users/register
        [HttpPost("register")]
        public async Task<ActionResult<User>> Register([FromBody] User user)
        {
            if (await _db.Users.AnyAsync(u => u.Login == user.Login))
                return BadRequest(new { error = "Логин занят" });

            user.DateOfCreate = DateTime.Now;
            _db.Users.Add(user);
            await _db.SaveChangesAsync();
            return CreatedAtAction(nameof(GetById), new { id = user.Id }, user);
        }

        // POST: api/users/login
        [HttpPost("login")]
        public async Task<ActionResult<object>> Login([FromBody] LoginRequest req)
        {
            var user = await _db.Users.FirstOrDefaultAsync(u =>
                u.Login == req.Login && u.PasswordHash == req.Password);

            if (user == null) return Unauthorized(new { error = "Неверный логин или пароль" });

            return Ok(new { userId = user.Id, token = $"fake-token-{user.Id}", fullName = user.FIO });
        }

        // GET: api/users/{id}
        [HttpGet("{id}")]
        public async Task<ActionResult<User>> GetById(int id)
        {
            var user = await _db.Users.FindAsync(id);
            return user == null ? NotFound() : Ok(user);
        }

        // GET: api/users/by-contact?value=+79991234567
        [HttpGet("by-contact")]
        public async Task<ActionResult<User>> GetByContact([FromQuery] string value)
        {
            var user = await _db.Users.FirstOrDefaultAsync(u => u.EmailOrPhone == value);
            return user == null ? NotFound() : Ok(user);
        }

        // PUT: api/users/{id}
        [HttpPut("{id}")]
        public async Task<IActionResult> Update(int id, [FromBody] User updated)
        {
            var user = await _db.Users.FindAsync(id);
            if (user == null) return NotFound();

            user.FIO = updated.FIO ?? user.FIO;
            user.EmailOrPhone = updated.EmailOrPhone ?? user.EmailOrPhone;
            if (!string.IsNullOrWhiteSpace(updated.PasswordHash))
                user.PasswordHash = updated.PasswordHash;

            await _db.SaveChangesAsync();
            return NoContent();
        }

        // GET: api/users/{userId}/orders
        [HttpGet("{userId}/orders")]
        public async Task<ActionResult<IEnumerable<Order>>> GetUserOrders(int userId)
        {
            var orders = await _db.Orders
                .Where(o => o.UserId == userId)
                .OrderByDescending(o => o.DateOfOrder)
                .ToListAsync();
            return Ok(orders);
        }

        // GET: api/users/orders/{orderId}/details
        [HttpGet("orders/{orderId}/details")]
        public async Task<ActionResult<object>> GetOrderDetails(int orderId)
        {
            var order = await _db.Orders.FindAsync(orderId);
            if (order == null) return NotFound();

            var items = await _db.OrderPositions
                .Where(op => op.OrderId == orderId)
                .ToListAsync();

            var itemsWithMedicines = new List<object>();
            foreach (var item in items)
            {
                var med = await _db.Medicines.FindAsync(item.MedicineId);
                itemsWithMedicines.Add(new
                {
                    item.Id,
                    item.MedicineId,
                    MedicineName = med?.Name,
                    item.Quantity,
                    item.UnitPrice,
                    Subtotal = item.Quantity * item.UnitPrice
                });
            }

            return Ok(new { order, items = itemsWithMedicines });
        }

        // POST: api/users/orders
        [HttpPost("orders")]
        public async Task<ActionResult<Order>> CreateOrder([FromBody] CreateOrderRequest req)
        {
            var user = await _db.Users.FindAsync(req.UserId);
            if (user == null) return BadRequest(new { error = "Пользователь не найден" });

            using var transaction = await _db.Database.BeginTransactionAsync();
            try
            {
                decimal total = 0;
                var orderItems = new List<OrderPosition>();

                foreach (var itemReq in req.Items)
                {
                    var med = await _db.Medicines.FindAsync(itemReq.MedicineId);
                    if (med == null) return BadRequest(new { error = $"Лекарство {itemReq.MedicineId} не найдено" });
                    if (med.TheRestOfTheLayout < itemReq.Quantity)
                        return BadRequest(new { error = $"Недостаточно {med.Name} на складе" });

                    total += med.Price * itemReq.Quantity;
                    orderItems.Add(new OrderPosition
                    {
                        MedicineId = med.Id,
                        Quantity = itemReq.Quantity,
                        UnitPrice = med.Price
                    });
                    med.TheRestOfTheLayout -= itemReq.Quantity;
                }

                var newOrder = new Order
                {
                    UserId = req.UserId,
                    DateOfOrder = DateTime.Now,
                    Status = "Новый",
                    PaymentMethod = req.PaymentMethod,
                    DeliveryMethod = req.DeliveryMethod,
                    Sum = total
                };

                if (req.DeliveryDate.HasValue)
                    newOrder.DateOfDelivery = req.DeliveryDate.Value;

                _db.Orders.Add(newOrder);
                await _db.SaveChangesAsync();

                foreach (var item in orderItems)
                {
                    item.OrderId = newOrder.Id;
                    _db.OrderPositions.Add(item);
                }
                await _db.SaveChangesAsync();

                _db.Notifications.Add(new Notification
                {
                    UserId = req.UserId,
                    Message = $"Ваш заказ №{newOrder.Id} принят",
                    CreatedDate = DateTime.Now,
                    IsRead = false
                });
                await _db.SaveChangesAsync();

                await transaction.CommitAsync();
                return CreatedAtAction(nameof(GetUserOrders), new { userId = newOrder.UserId }, newOrder);
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        }

        // POST: api/users/orders/{orderId}/repeat
        [HttpPost("orders/{orderId}/repeat")]
        public async Task<ActionResult<Order>> RepeatOrder(int orderId)
        {
            var oldOrder = await _db.Orders.FindAsync(orderId);
            if (oldOrder == null) return NotFound();

            var items = await _db.OrderPositions.Where(op => op.OrderId == orderId).ToListAsync();

            var req = new CreateOrderRequest
            {
                UserId = oldOrder.UserId,
                PaymentMethod = oldOrder.PaymentMethod,
                DeliveryMethod = oldOrder.DeliveryMethod,
                Items = items.Select(i => new OrderItemRequest
                {
                    MedicineId = i.MedicineId,
                    Quantity = i.Quantity
                }).ToList()
            };

            return await CreateOrder(req);
        }

        // GET: api/users/{userId}/notifications
        [HttpGet("{userId}/notifications")]
        public async Task<ActionResult<IEnumerable<Notification>>> GetNotifications(
            int userId, [FromQuery] bool? unreadOnly)
        {
            var query = _db.Notifications.Where(n => n.UserId == userId);
            if (unreadOnly == true) query = query.Where(n => !n.IsRead);

            return Ok(await query.OrderByDescending(n => n.CreatedDate).ToListAsync());
        }

        // PUT: api/users/notifications/{id}/read
        [HttpPut("notifications/{id}/read")]
        public async Task<IActionResult> MarkAsRead(int id)
        {
            var notif = await _db.Notifications.FindAsync(id);
            if (notif == null) return NotFound();

            notif.IsRead = true;
            await _db.SaveChangesAsync();
            return NoContent();
        }

        // GET: api/users/{userId}/discounts
        [HttpGet("{userId}/discounts")]
        public async Task<ActionResult<object>> GetUserDiscounts(int userId)
        {
            return Ok(new[] {
                new { discountId = 1, description = "Скидка 10% на ОРВИ", validUntil = "2026-06-01" }
            });
        }
    }

    // DTO для запросов
    public class LoginRequest { public string Login { get; set; } = string.Empty; public string Password { get; set; } = string.Empty; }
    public class OrderItemRequest { public int MedicineId { get; set; } public int Quantity { get; set; } }
    public class CreateOrderRequest
    {
        public int UserId { get; set; }
        public string PaymentMethod { get; set; } = "Наличные";
        public string DeliveryMethod { get; set; } = "Самовывоз";
        public DateTime? DeliveryDate { get; set; }
        public List<OrderItemRequest> Items { get; set; } = new();
    }
}