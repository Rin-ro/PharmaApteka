using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PharmaApteka.Api.Data;
using AptekaLib;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace PharmaApteka.Api.Controllers
{
    [Route("api/cart")]
    [ApiController]
    public class CartController : ControllerBase
    {
        private readonly AppDbContext _db;

        public CartController(AppDbContext db)
        {
            _db = db;
        }

        // 1. Получить все товары в корзине пользователя
        // Возвращаем расширенную информацию (название лекарства и цену), чтобы WPF не делал лишний запрос
        [HttpGet("{userId}")]
        public async Task<ActionResult> GetCart(int userId)
        {
            // Берем элементы корзины и соединяем с лекарствами
            var items = await (
                from cartItem in _db.CartItems
                join medicine in _db.Medicines on cartItem.MedicineId equals medicine.Id
                where cartItem.UserId == userId
                select new
                {
                    CartItemId = cartItem.Id,
                    UserId = cartItem.UserId,
                    MedicineId = medicine.Id,
                    MedicineName = medicine.Name,
                    Price = medicine.Price,
                    Quantity = cartItem.Quantity,
                    AddedDate = cartItem.AddedDate
                }
            ).ToListAsync();

            return Ok(items);
        }

        // 2. Добавить лекарство в корзину
        [HttpPost("add")]
        public async Task<ActionResult> AddToCart([FromBody] AddToCartRequest request)
        {
            // Проверяем, есть ли лекарство в наличии
            var medicine = await _db.Medicines.FindAsync(request.MedicineId);
            if (medicine == null) return NotFound("Лекарство не найдено");

            // Проверяем, есть ли уже в корзине этот товар
            var existingItem = await _db.CartItems
                .FirstOrDefaultAsync(c => c.UserId == request.UserId && c.MedicineId == request.MedicineId);

            if (existingItem != null)
            {
                // Если есть — увеличиваем количество
                existingItem.Quantity += request.Quantity;
            }
            else
            {
                // Если нет — создаем новую запись
                var newItem = new CartItem
                {
                    UserId = request.UserId,
                    MedicineId = request.MedicineId,
                    Quantity = request.Quantity,
                    AddedDate = DateTime.Now
                };
                _db.CartItems.Add(newItem);
            }

            await _db.SaveChangesAsync();
            return Ok(new { message = "Товар добавлен в корзину" });
        }

        // 3. Удалить товар из корзины
        [HttpDelete("remove/{userId}/{medicineId}")]
        public async Task<ActionResult> RemoveFromCart(int userId, int medicineId)
        {
            var item = await _db.CartItems
                .FirstOrDefaultAsync(c => c.UserId == userId && c.MedicineId == medicineId);

            if (item == null) return NotFound("Товар не найден в корзине");

            _db.CartItems.Remove(item);
            await _db.SaveChangesAsync();
            return NoContent();
        }

        // 4. Очистить корзину
        [HttpDelete("clear/{userId}")]
        public async Task<ActionResult> ClearCart(int userId)
        {
            var items = await _db.CartItems.Where(c => c.UserId == userId).ToListAsync();
            _db.CartItems.RemoveRange(items);
            await _db.SaveChangesAsync();
            return NoContent();
        }
    }

    // Класс для тела запроса при добавлении в корзину
    public class AddToCartRequest
    {
        public int UserId { get; set; }
        public int MedicineId { get; set; }
        public int Quantity { get; set; } = 1;
    }
}