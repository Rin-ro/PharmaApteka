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
        public async Task<ActionResult<IEnumerable<Medicine>>> GetAll([FromQuery] string? sort)
        {
            var query = _db.Medicines.AsQueryable();
            query = sort switch { "price" => query.OrderBy(m => m.Price), 
                "price_desc" => query.OrderByDescending(m => m.Price), 
                "name" => query.OrderBy(m => m.Name), _ => query };
            return Ok(await query.ToListAsync());
        }

        [HttpGet("{id}")]
        public async Task<ActionResult<Medicine>> GetById(int id)
        {
            var med = await _db.Medicines.FindAsync(id);
            return med == null ? NotFound() : Ok(med);
        }

        [HttpGet("category/{categoryId}")]
        public async Task<ActionResult<IEnumerable<Medicine>>> GetByCategory(int categoryId) =>
            Ok(await _db.Medicines.Where(m => m.CategoryId == categoryId).ToListAsync());

        [HttpGet("categories")]
        public async Task<ActionResult<IEnumerable<Category>>> GetCategories() =>
            Ok(await _db.Categories.ToListAsync());

        [HttpGet("search")]
        public async Task<ActionResult<IEnumerable<Medicine>>> Search([FromQuery] string query) =>
            Ok(await _db.Medicines.Where(m => m.Name.Contains(query) || m.Description.Contains(query)).ToListAsync());

        [HttpGet("low-stock")]
        public async Task<ActionResult<IEnumerable<Medicine>>> GetLowStock([FromQuery] int threshold = 10) =>
            Ok(await _db.Medicines.Where(m => m.TheRestOfTheLayout <= threshold).ToListAsync());
    }
}