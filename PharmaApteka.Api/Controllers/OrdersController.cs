using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PharmaApteka.Api.Data;
using PharmaApteka.Api.Models;
using AptekaLib;

namespace PharmaApteka.Api.Controllers
{
    [Route("api/orders")]
    [ApiController]
    public class OrdersController : ControllerBase
    {
        private readonly AppDbContext _db;
        public OrdersController(AppDbContext db) => _db = db;

        [HttpGet("{orderId}/details")]
        public async Task<ActionResult<object>> GetDetails(int orderId)
        {
            var order = await _db.Orders.FindAsync(orderId);
            if (order == null) return NotFound();
            var items = await _db.OrderPositions.Where(op => op.OrderId == orderId).ToListAsync();
            var details = new List<object>();
            foreach (var item in items)
            {
                var med = await _db.Medicines.FindAsync(item.MedicineId);
                details.Add(new { item.Id, MedicineId = item.MedicineId, MedicineName = med?.Name, item.Quantity, item.UnitPrice, Subtotal = item.Quantity * item.UnitPrice });
            }
            return Ok(new { order.Id, order.UserId, order.DateOfOrder, order.Status, order.PaymentMethod, order.DeliveryMethod, order.Sum, Items = details });
        }

        [HttpPost]
        public async Task<ActionResult<Order>> Create([FromBody] CreateOrderRequest req)
        {
            var user = await _db.Users.FindAsync(req.UserId);
            if (user == null) return BadRequest(new { error = "Пользователь не найден" });

            using var tx = await _db.Database.BeginTransactionAsync();
            try
            {
                decimal total = 0;
                var positions = new List<OrderPosition>();

                foreach (var itemReq in req.Items)
                {
                    var med = await _db.Medicines.FindAsync(itemReq.MedicineId);
                    if (med == null) return BadRequest(new { error = $"Лекарство {itemReq.MedicineId} не найдено" });
                    if (med.TheRestOfTheLayout < itemReq.Quantity) return BadRequest(new { error = $"Недостаточно {med.Name}" });

                    total += med.Price * itemReq.Quantity;
                    positions.Add(new OrderPosition { MedicineId = med.Id, Quantity = itemReq.Quantity, UnitPrice = med.Price });
                    med.TheRestOfTheLayout -= itemReq.Quantity;
                }

                var order = new Order
                {
                    UserId = req.UserId,
                    DateOfOrder = DateTime.Now,
                    Status = "Новый",
                    PaymentMethod = req.PaymentMethod,
                    DeliveryMethod = req.DeliveryMethod,
                    Sum = total,
                    DateOfDelivery = req.DeliveryDate ?? DateTime.Now.AddDays(3)
                };
                _db.Orders.Add(order);
                await _db.SaveChangesAsync();

                foreach (var pos in positions) { pos.OrderId = order.Id; _db.OrderPositions.Add(pos); }
                await _db.SaveChangesAsync();

                var cartItems = await _db.CartItems.Where(c => c.UserId == req.UserId).ToListAsync();
                _db.CartItems.RemoveRange(cartItems);
                await _db.SaveChangesAsync();

                _db.Notifications.Add(new Notification { UserId = req.UserId, Message = $"Заказ №{order.Id} принят", CreatedDate = DateTime.Now, IsRead = false });
                await _db.SaveChangesAsync();

                await tx.CommitAsync();
                return CreatedAtAction(nameof(GetDetails), new { orderId = order.Id }, order);
            }
            catch { await tx.RollbackAsync(); throw; }
        }

        [HttpPost("{orderId}/repeat")]
        public async Task<ActionResult<Order>> Repeat(int orderId)
        {
            var oldOrder = await _db.Orders.FindAsync(orderId);
            if (oldOrder == null) return NotFound();
            var items = await _db.OrderPositions.Where(op => op.OrderId == orderId).ToListAsync();
            var req = new CreateOrderRequest
            {
                UserId = oldOrder.UserId,
                PaymentMethod = oldOrder.PaymentMethod,
                DeliveryMethod = oldOrder.DeliveryMethod,
                Items = items.Select(i => new OrderItemRequest { MedicineId = i.MedicineId, Quantity = i.Quantity }).ToList()
            };
            return await Create(req);
        }
    }
}