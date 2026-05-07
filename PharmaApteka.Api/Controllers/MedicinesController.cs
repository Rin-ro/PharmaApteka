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

        // GET: api/medicines
        [HttpGet]
        public async Task<ActionResult<IEnumerable<Medicine>>> GetAll([FromQuery] string? sort)
        {
            var query = _db.Medicines.AsQueryable();
            query = sort switch
            {
                "price" => query.OrderBy(m => m.Price),
                "price_desc" => query.OrderByDescending(m => m.Price),
                "name" => query.OrderBy(m => m.Name),
                _ => query
            };
            return Ok(await query.ToListAsync());
        }

        // GET: api/medicines/{id}
        [HttpGet("{id}")]
        public async Task<ActionResult<Medicine>> GetById(int id)
        {
            var med = await _db.Medicines.FindAsync(id);
            return med == null ? NotFound() : Ok(med);
        }

        // GET: api/medicines/category/{categoryId}
        [HttpGet("category/{categoryId}")]
        public async Task<ActionResult<IEnumerable<Medicine>>> GetByCategory(int categoryId)
        {
            var meds = await _db.Medicines.Where(m => m.CategoryId == categoryId).ToListAsync();
            return Ok(meds);
        }

        // GET: api/medicines/categories
        [HttpGet("categories")]
        public async Task<ActionResult<IEnumerable<Category>>> GetCategories()
        {
            return Ok(await _db.Categories.ToListAsync());
        }

        // GET: api/medicines/search?query=аспирин
        [HttpGet("search")]
        public async Task<ActionResult<IEnumerable<Medicine>>> Search([FromQuery] string query)
        {
            var meds = await _db.Medicines
                .Where(m => m.Name.Contains(query) || m.Description.Contains(query))
                .ToListAsync();
            return Ok(meds);
        }

        // GET: api/medicines/low-stock
        [HttpGet("low-stock")]
        public async Task<ActionResult<IEnumerable<Medicine>>> GetLowStock([FromQuery] int threshold = 10)
        {
            var meds = await _db.Medicines.Where(m => m.TheRestOfTheLayout <= threshold).ToListAsync();
            return Ok(meds);
        }
    }
}