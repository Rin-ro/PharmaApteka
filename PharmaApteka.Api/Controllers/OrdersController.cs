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

        // GET: api/orders
        [HttpGet]
        public async Task<ActionResult<IEnumerable<Order>>> GetAll()
        {
            var orders = await _db.Orders
                .OrderByDescending(o => o.DateOfOrder)
                .ToListAsync();
            return Ok(orders);
        }

        // GET: api/orders/{id}
        [HttpGet("{id}")]
        public async Task<ActionResult<object>> GetOrderDetails(int id)
        {
            var order = await _db.Orders.FirstOrDefaultAsync(o => o.Id == id);
            if (order == null) return NotFound();

            var items = await _db.OrderPositions
                .Where(op => op.OrderId == id)
                .ToListAsync();

            var itemsWithMedicines = new List<object>();
            foreach (var item in items)
            {
                var med = await _db.Medicines.FindAsync(item.MedicineId);
                itemsWithMedicines.Add(new
                {
                    item.Id,
                    MedicineId = item.MedicineId,
                    MedicineName = med?.Name,
                    item.Quantity,
                    item.UnitPrice,
                    Subtotal = item.Quantity * item.UnitPrice
                });
            }

            // Получаем пользователя отдельно, если нужно имя
            var user = await _db.Users.FindAsync(order.UserId);

            return Ok(new
            {
                order.Id,
                order.UserId,
                UserName = user?.FIO,  // ← берём из отдельного запроса
                order.DateOfOrder,
                order.Status,
                order.PaymentMethod,
                order.DeliveryMethod,
                order.Sum,
                Items = itemsWithMedicines
            });
        }

        // GET: api/orders/user/{userId}
        [HttpGet("user/{userId}")]
        public async Task<ActionResult<IEnumerable<Order>>> GetUserOrders(int userId)
        {
            var orders = await _db.Orders
                .Where(o => o.UserId == userId)
                .OrderByDescending(o => o.DateOfOrder)
                .ToListAsync();
            return Ok(orders);
        }

        // POST: api/orders/{orderId}/repeat
        [HttpPost("{orderId}/repeat")]
        public async Task<ActionResult<Order>> RepeatOrder(int orderId)
        {
            var oldOrder = await _db.Orders.FindAsync(orderId);
            if (oldOrder == null) return NotFound();

            var items = await _db.OrderPositions
                .Where(op => op.OrderId == orderId)
                .ToListAsync();

            using var transaction = await _db.Database.BeginTransactionAsync();
            try
            {
                decimal total = 0;
                var newItems = new List<OrderPosition>();

                foreach (var item in items)
                {
                    var med = await _db.Medicines.FindAsync(item.MedicineId);
                    if (med == null) return BadRequest(new { error = $"Лекарство {item.MedicineId} не найдено" });
                    if (med.TheRestOfTheLayout < item.Quantity)
                        return BadRequest(new { error = $"Недостаточно {med.Name} на складе" });

                    total += med.Price * item.Quantity;
                    newItems.Add(new OrderPosition
                    {
                        MedicineId = med.Id,
                        Quantity = item.Quantity,
                        UnitPrice = med.Price
                    });
                    med.TheRestOfTheLayout -= item.Quantity;
                }

                var newOrder = new Order
                {
                    UserId = oldOrder.UserId,
                    DateOfOrder = DateTime.Now,
                    Status = "Новый",
                    PaymentMethod = oldOrder.PaymentMethod,
                    DeliveryMethod = oldOrder.DeliveryMethod,
                    Sum = total
                };

                _db.Orders.Add(newOrder);
                await _db.SaveChangesAsync();

                foreach (var item in newItems)
                {
                    item.OrderId = newOrder.Id;
                    _db.OrderPositions.Add(item);
                }
                await _db.SaveChangesAsync();

                await transaction.CommitAsync();
                return CreatedAtAction(nameof(GetOrderDetails), new { id = newOrder.Id }, newOrder);
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        }
    }
}