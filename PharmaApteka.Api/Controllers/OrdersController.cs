using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PharmaApteka.Api.Data;
using AptekaLib;

namespace PharmaApteka.Api.Controllers
{
    [Route("api/orders")]
    [ApiController]
    public class OrdersController : ControllerBase
    {
        private readonly AppDbContext _db;
        public OrdersController(AppDbContext db) => _db = db;

        [HttpGet]
        public async Task<ActionResult<IEnumerable<Order>>> GetAll()
        {
            return await _db.Orders.OrderByDescending(o => o.DateOfOrder).ToListAsync();
        }

        [HttpGet("user/{userId}")]
        public async Task<ActionResult<IEnumerable<Order>>> GetUserOrders(int userId)
        {
            return await _db.Orders.Where(o => o.UserId == userId)
                .OrderByDescending(o => o.DateOfOrder).ToListAsync();
        }

        [HttpGet("{id}/details")]
        public async Task<ActionResult> GetOrderDetails(int id)
        {
            var order = await _db.Orders.FindAsync(id);
            if (order == null) return NotFound(new { error = "Заказ не найден" });

            var user = await _db.Users.FindAsync(order.UserId);
            var items = await _db.OrderPositions.Where(o => o.OrderId == id).ToListAsync();
            var result = new List<object>();

            foreach (var item in items)
            {
                var med = await _db.Medicines.FindAsync(item.MedicineId);
                result.Add(new
                {
                    item.Id,
                    item.MedicineId,
                    medicineName = med?.Name,
                    item.Quantity,
                    item.UnitPrice,
                    subtotal = item.Quantity * item.UnitPrice
                });
            }

            return Ok(new
            {
                order.Id,
                order.UserId,
                userName = user?.FIO,
                order.DateOfOrder,
                order.Status,
                order.PaymentMethod,
                order.DeliveryMethod,
                order.DeliveryDate,   // требует наличия DeliveryDate в классе Order
                order.Sum,
                items = result
            });
        }

        [HttpPost]
        public async Task<ActionResult<Order>> CreateOrder([FromBody] CreateOrderRequest req)
        {
            var user = await _db.Users.FindAsync(req.UserId);
            if (user == null) return BadRequest(new { error = "Пользователь не найден" });

            using var transaction = await _db.Database.BeginTransactionAsync();
            try
            {
                decimal total = 0;
                var positions = new List<OrderPosition>();

                foreach (var item in req.Items)
                {
                    var med = await _db.Medicines.FindAsync(item.MedicineId);
                    if (med == null) return BadRequest(new { error = "Лекарство не найдено" });
                    if (med.TheRestOfTheLayout < item.Quantity)
                        return BadRequest(new { error = $"Недостаточно {med.Name} на складе" });

                    total += med.Price * item.Quantity;
                    positions.Add(new OrderPosition
                    {
                        MedicineId = med.Id,
                        Quantity = item.Quantity,
                        UnitPrice = med.Price
                    });

                    med.TheRestOfTheLayout -= item.Quantity;
                }

                var order = new Order
                {
                    UserId = req.UserId,
                    DateOfOrder = DateTime.Now,
                    Status = "Новый",
                    PaymentMethod = req.PaymentMethod,
                    DeliveryMethod = req.DeliveryMethod,
                    DeliveryDate = req.DeliveryDate,
                    Sum = total
                };

                _db.Orders.Add(order);
                await _db.SaveChangesAsync();

                foreach (var pos in positions)
                {
                    pos.OrderId = order.Id;
                    _db.OrderPositions.Add(pos);
                }
                await _db.SaveChangesAsync();

                var cartItems = await _db.CartItems.Where(c => c.UserId == req.UserId).ToListAsync();
                _db.CartItems.RemoveRange(cartItems);
                await _db.SaveChangesAsync();

                _db.Notifications.Add(new Notification
                {
                    UserId = req.UserId,
                    Message = $"Ваш заказ №{order.Id} принят. Сумма: {total}",
                    CreatedDate = DateTime.Now
                });
                await _db.SaveChangesAsync();

                await transaction.CommitAsync();
                return CreatedAtAction(nameof(GetOrderDetails), new { id = order.Id }, order);
            }
            catch
            {
                await transaction.RollbackAsync();
                return StatusCode(500, new { error = "Ошибка при создании заказа" });
            }
        }

        [HttpPut("{id}/status")]
        public async Task<IActionResult> UpdateStatus(int id, [FromBody] UpdateStatusRequest req)
        {
            var order = await _db.Orders.FindAsync(id);
            if (order == null) return NotFound(new { error = "Заказ не найден" });
            order.Status = req.Status;
            await _db.SaveChangesAsync();

            _db.Notifications.Add(new Notification
            {
                UserId = order.UserId,
                Message = $"Статус заказа №{id} изменён на {req.Status}",
                CreatedDate = DateTime.Now
            });
            await _db.SaveChangesAsync();
            return NoContent();
        }

        [HttpPost("{id}/repeat")]
        public async Task<ActionResult<Order>> RepeatOrder(int id)
        {
            var old = await _db.Orders.FindAsync(id);
            if (old == null) return NotFound(new { error = "Заказ не найден" });

            var oldItems = await _db.OrderPositions.Where(o => o.OrderId == id).ToListAsync();
            var newReq = new CreateOrderRequest
            {
                UserId = old.UserId,
                PaymentMethod = old.PaymentMethod,
                DeliveryMethod = old.DeliveryMethod,
                Items = oldItems.Select(i => new OrderItemRequest
                {
                    MedicineId = i.MedicineId,
                    Quantity = i.Quantity
                }).ToList()
            };

            return await CreateOrder(newReq);
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> CancelOrder(int id)
        {
            var order = await _db.Orders.FindAsync(id);
            if (order == null) return NotFound(new { error = "Заказ не найден" });
            if (order.Status == "Доставлен" || order.Status == "Отменен")
                return BadRequest(new { error = "Нельзя отменить заказ в таком статусе" });

            var items = await _db.OrderPositions.Where(o => o.OrderId == id).ToListAsync();
            foreach (var item in items)
            {
                var med = await _db.Medicines.FindAsync(item.MedicineId);
                if (med != null) med.TheRestOfTheLayout += item.Quantity;
            }

            order.Status = "Отменен";
            await _db.SaveChangesAsync();
            return NoContent();
        }
    }

    public class CreateOrderRequest
    {
        public int UserId { get; set; }
        public string PaymentMethod { get; set; } = "Наличные";
        public string DeliveryMethod { get; set; } = "Самовывоз";
        public DateTime? DeliveryDate { get; set; }
        public List<OrderItemRequest> Items { get; set; } = new();
    }

    public class OrderItemRequest
    {
        public int MedicineId { get; set; }
        public int Quantity { get; set; }
    }

    public class UpdateStatusRequest
    {
        public string Status { get; set; } = "";
    }
}