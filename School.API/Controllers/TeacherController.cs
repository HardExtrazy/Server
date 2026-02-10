using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using School.API.Data;
using School.API.Models.DTOs;
using System.Security.Claims;

namespace School.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class TeacherController : ControllerBase
    {
        private readonly SchoolDbContext _context;

        public TeacherController(SchoolDbContext context)
        {
            _context = context;
        }

        [HttpGet("teachers")]
        public async Task<IActionResult> GetTeachers()
        {
            try
            {
                // 1. Получаем ID текущего пользователя из токена
                var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (string.IsNullOrEmpty(userIdClaim) || !int.TryParse(userIdClaim, out int currentUserId))
                {
                    return Unauthorized(new { message = "Не удалось определить пользователя" });
                }

                // 2. Находим текущего пользователя и его роль
                var currentUser = await _context.Users
                    .Include(u => u.Role)
                    .FirstOrDefaultAsync(u => u.Id == currentUserId);
             

                // 3. Начинаем запрос для получения пользователей
                var usersQuery = _context.Users
                    .Include(u => u.Role)
                    .Where(u => u.Role != null);

                // 4. Применяем фильтр в зависимости от роли текущего пользователя
                if (currentUser?.RoleId == 2) // Зам. дир. по осн. деят.
                {
                    usersQuery = usersQuery.Where(u => u.RoleId == 5); // Только user с RoleId = 5
                }
                else if (currentUser?.RoleId == 3) // Зам. дир. курир. нач. обр.
                {
                    usersQuery = usersQuery.Where(u => u.RoleId == 4); // Только user с RoleId = 4
                }
                // Для Директора фильтр не применяем

                // 5. Получаем пользователей
                var users = await usersQuery.ToListAsync();

                // 6. Получаем предметы для каждого учителя
                var teacherDtos = new List<TeacherDto>();

                foreach (var user in users)
                {
                    // Находим предметы учителя через таблицу userSubject
                    var subjectNames = await _context.UserSubjects
                        .Where(us => us.UserId == user.Id)
                        .Join(_context.Subjects,
                            us => us.SubjectId,
                            s => s.Id,
                            (us, s) => s.Name)
                        .ToListAsync();

                    // Преобразуем список предметов в строку
                    var subjectsString = string.Join(", ", subjectNames);

                    teacherDtos.Add(new TeacherDto
                    {
                        Id = user.Id,
                        FirstName = user.FirstName,
                        LastName = user.LastName,
                        Surename = user.Surename ?? string.Empty,
                        Subjects = subjectsString
                    });
                }

                return Ok(teacherDtos);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "Ошибка сервера", error = ex.Message });
            }
        }
    }
}