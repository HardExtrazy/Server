using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using School.API.Data;
using School.API.Models.DTOs;

namespace School.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class ReferenceController : ControllerBase
    {
        private readonly SchoolDbContext _context;

        public ReferenceController(SchoolDbContext context)
        {
            _context = context;
        }

        /// <summary>
        /// Получение справочных данных для регистрации
        /// </summary>
        [HttpGet("register-data")]
        public async Task<IActionResult> GetRegisterReferenceData()
        {
            try
            {
                var educations = await _context.Educations
                    .Select(e => new ReferenceItemDto
                    {
                        Id = e.Id,
                        Name = e.Name
                    })
                    .ToListAsync();

                var roles = await _context.Roles
                    .Select(r => new ReferenceItemDto
                    {
                        Id = r.Id,
                        Name = r.Name
                    })
                    .ToListAsync();

                var result = new ReferenceDataDto
                {
                    Educations = educations,
                    Roles = roles
                };

                return Ok(result);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    message = "Ошибка при получении справочных данных",
                    error = ex.Message
                });
            }
        }

        /// <summary>
        /// Получение списка образований
        /// </summary>
        [HttpGet("educations")]
        public async Task<IActionResult> GetEducations()
        {
            var educations = await _context.Educations
                .Select(e => new ReferenceItemDto
                {
                    Id = e.Id,
                    Name = e.Name
                })
                .ToListAsync();

            return Ok(educations);
        }

        /// <summary>
        /// Получение списка должностей
        /// </summary>
        [HttpGet("roles")]
        public async Task<IActionResult> GetRoles()
        {
            var roles = await _context.Roles
                .Select(r => new ReferenceItemDto
                {
                    Id = r.Id,
                    Name = r.Name
                })
                .ToListAsync();

            return Ok(roles);
        }
    }
}