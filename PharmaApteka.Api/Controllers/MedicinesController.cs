using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PharmaApteka.Api.Data;
using AptekaLib;

namespace PharmaApteka.Api.Controllers
{
    [Route("api/medicines")]
    [ApiController]
    public class MedicinesController : ControllerBase
    {
        private readonly AppDbContext _db;
        public MedicinesController(AppDbContext db) => _db = db;

        [HttpGet]
        public async Task<ActionResult<IEnumerable<Medicine>>> GetAll(
            [FromQuery] int? categoryId,
            [FromQuery] string? search,
            [FromQuery] string? sortBy = "name",
            [FromQuery] bool ascending = true)
        {
            var query = _db.Medicines.AsQueryable();
            if (categoryId.HasValue) query = query.Where(m => m.CategoryId == categoryId);
            if (!string.IsNullOrWhiteSpace(search))
                query = query.Where(m => m.Name.Contains(search) || m.Description.Contains(search));

            query = sortBy switch
            {
                "price" => ascending ? query.OrderBy(m => m.Price) : query.OrderByDescending(m => m.Price),
                "expiration" => ascending ? query.OrderBy(m => m.ExpirationDate) : query.OrderByDescending(m => m.ExpirationDate),
                _ => ascending ? query.OrderBy(m => m.Name) : query.OrderByDescending(m => m.Name)
            };

            return Ok(await query.ToListAsync());
        }

        [HttpGet("{id}")]
        public async Task<ActionResult<Medicine>> GetById(int id)
        {
            var med = await _db.Medicines.FindAsync(id);
            return med == null ? NotFound(new { error = "Лекарство не найдено" }) : Ok(med);
        }

        [HttpGet("category/{categoryId}")]
        public async Task<ActionResult<IEnumerable<Medicine>>> GetByCategory(int categoryId)
        {
            return Ok(await _db.Medicines.Where(m => m.CategoryId == categoryId).ToListAsync());
        }

        [HttpGet("low-stock")]
        public async Task<ActionResult<IEnumerable<Medicine>>> GetLowStock([FromQuery] int threshold = 10)
        {
            return Ok(await _db.Medicines.Where(m => m.TheRestOfTheLayout <= threshold).ToListAsync());
        }

        [HttpPost]
        public async Task<ActionResult<Medicine>> Add([FromBody] Medicine med)
        {
            if (string.IsNullOrWhiteSpace(med.Name)) return BadRequest(new { error = "Название обязательно" });
            _db.Medicines.Add(med);
            await _db.SaveChangesAsync();
            return CreatedAtAction(nameof(GetById), new { id = med.Id }, med);
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> Update(int id, [FromBody] Medicine med)
        {
            if (id != med.Id) return BadRequest(new { error = "Несоответствие ID" });
            var existing = await _db.Medicines.FindAsync(id);
            if (existing == null) return NotFound(new { error = "Лекарство не найдено" });

            existing.Name = med.Name;
            existing.Description = med.Description;
            existing.Fabricator = med.Fabricator;
            existing.Price = med.Price;
            existing.ExpirationDate = med.ExpirationDate;
            existing.FormOfRelease = med.FormOfRelease;
            existing.CategoryId = med.CategoryId;
            existing.TheRestOfTheLayout = med.TheRestOfTheLayout;
            existing.Prescription = med.Prescription;

            await _db.SaveChangesAsync();
            return NoContent();
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(int id)
        {
            var med = await _db.Medicines.FindAsync(id);
            if (med == null) return NotFound(new { error = "Лекарство не найдено" });
            var used = await _db.OrderPositions.AnyAsync(o => o.MedicineId == id);
            if (used) return BadRequest(new { error = "Лекарство используется в заказах" });

            _db.Medicines.Remove(med);
            await _db.SaveChangesAsync();
            return NoContent();
        }
    }
}