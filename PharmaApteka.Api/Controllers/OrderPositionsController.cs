using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PharmaApteka.Api.Data;
using AptekaLib;

namespace PharmaApteka.Api.Controllers
{
    [Route("api/orderpositions")]
    [ApiController]
    public class OrderPositionsController : ControllerBase
    {
        private readonly AppDbContext _db;
        public OrderPositionsController(AppDbContext db) => _db = db;

        [HttpGet]
        public async Task<ActionResult<IEnumerable<OrderPosition>>> GetAll()
        {
            return await _db.OrderPositions.ToListAsync();
        }

        [HttpGet("{id}")]
        public async Task<ActionResult<OrderPosition>> GetById(int id)
        {
            var pos = await _db.OrderPositions.FindAsync(id);
            return pos == null ? NotFound() : Ok(pos);
        }

        [HttpPost]
        public async Task<ActionResult<OrderPosition>> Create([FromBody] OrderPosition pos)
        {
            _db.OrderPositions.Add(pos);
            await _db.SaveChangesAsync();
            return CreatedAtAction(nameof(GetById), new { id = pos.Id }, pos);
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> Update(int id, [FromBody] OrderPosition pos)
        {
            if (id != pos.Id) return BadRequest(new { error = "Несоответствие ID" });
            _db.Entry(pos).State = EntityState.Modified;
            await _db.SaveChangesAsync();
            return NoContent();
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(int id)
        {
            var pos = await _db.OrderPositions.FindAsync(id);
            if (pos == null) return NotFound(new { error = "Позиция не найдена" });
            _db.OrderPositions.Remove(pos);
            await _db.SaveChangesAsync();
            return NoContent();
        }
    }
}