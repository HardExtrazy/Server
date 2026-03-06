using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using School.API.Data;
using Microsoft.EntityFrameworkCore;

namespace School.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class SchedualController : ControllerBase
    {
        private readonly SchoolDbContext _context;

        public SchedualController(SchoolDbContext context)
        {
            _context = context;
        }

        [HttpPost("clear")]
        public async Task<IActionResult> ClearSchedual()
        {
            try
            {
                var allScheduals = await _context.Scheduals.ToListAsync();
                _context.Scheduals.RemoveRange(allScheduals);
                await _context.SaveChangesAsync();
                return Ok(new { message = "Таблица расписания очищена" });
            }
            catch (Exception ex)
            {
                return BadRequest(new { error = ex.Message });
            }
        }
    }
}

   
