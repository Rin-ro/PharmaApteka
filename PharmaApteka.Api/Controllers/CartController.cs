using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PharmaApteka.Api.Data;
using AptekaLib;

namespace PharmaApteka.Api.Controllers
{
    [Route("api/cart")]
    [ApiController]
    public class CartController : ControllerBase
    {
        private readonly AppDbContext _db;
        public CartController(AppDbContext db) => _db = db;

        [HttpGet("{userId}")]
        public async Task<ActionResult> GetCart(int userId)
        {
            var items = await _db.CartItems
                .Where(c => c.UserId == userId)
                .Join(_db.Medicines, c => c.MedicineId, m => m.Id,
                    (c, m) => new {
                        cartItemId = c.Id,
                        medicineId = m.Id,
                        medicineName = m.Name,
                        price = m.Price,
                        quantity = c.Quantity,
                        addedDate = c.AddedDate
                    })
                .ToListAsync();

            return Ok(new
            {
                userId,
                items,
                totalAmount = items.Sum(i => i.price * i.quantity)
            });
        }

        [HttpPost("add")]
        public async Task<ActionResult> AddToCart([FromBody] AddToCartRequest req)
        {
            var med = await _db.Medicines.FindAsync(req.MedicineId);
            if (med == null) return NotFound(new { error = "Лекарство не найдено" });
            if (med.TheRestOfTheLayout < req.Quantity)
                return BadRequest(new { error = "Недостаточно на складе" });

            var existing = await _db.CartItems
                .FirstOrDefaultAsync(c => c.UserId == req.UserId && c.MedicineId == req.MedicineId);
            if (existing != null)
                existing.Quantity += req.Quantity;
            else
                _db.CartItems.Add(new CartItem
                {
                    UserId = req.UserId,
                    MedicineId = req.MedicineId,
                    Quantity = req.Quantity
                });

            await _db.SaveChangesAsync();
            return Ok(new { success = true });
        }

        [HttpDelete("remove/{userId}/{medicineId}")]
        public async Task<IActionResult> RemoveFromCart(int userId, int medicineId)
        {
            var item = await _db.CartItems.FirstOrDefaultAsync(c => c.UserId == userId && c.MedicineId == medicineId);
            if (item == null) return NotFound(new { error = "Позиция не найдена" });
            _db.CartItems.Remove(item);
            await _db.SaveChangesAsync();
            return NoContent();
        }

        [HttpDelete("clear/{userId}")]
        public async Task<IActionResult> ClearCart(int userId)
        {
            var items = await _db.CartItems.Where(c => c.UserId == userId).ToListAsync();
            _db.CartItems.RemoveRange(items);
            await _db.SaveChangesAsync();
            return NoContent();
        }
    }

    public class AddToCartRequest
    {
        public int UserId { get; set; }
        public int MedicineId { get; set; }
        public int Quantity { get; set; } = 1;
    }
}