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
    public class ClassController : ControllerBase
    {
        private readonly SchoolDbContext _context;

        public ClassController(SchoolDbContext context)
        {
            _context = context;
        }

        [HttpGet("classes")]
        public async Task<IActionResult> GetClasses()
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

                if (currentUser == null)
                {
                    return NotFound(new { message = "Пользователь не найден" });
                }

                // 3. Запрос для классов
                var classesQuery = _context.Classes.AsQueryable();

                // 4. Распределяем классы по роли пользователя
                //Для директора все классы
                if (currentUser.RoleId == 2) // Зам. дир. по осн. деят.
                {
                    //5-11 классы
                    classesQuery = classesQuery
                        .Where(c => c.Number >= 5 && c.Number <= 11);
                }
                else if (currentUser.RoleId == 3) // Зам. дир. курир. нач. обр.
                {
                    //1-4 классы
                    classesQuery = classesQuery
                        .Where(c => c.Number >= 1 && c.Number <= 4);
                }
 

                // 5. Получаем классы с руководителями
                var classDtos = await classesQuery
                    .Select(c => new
                    {
                        Class = c,
                        MentorUser = c.User != null ? new
                        {
                            c.User.Id,
                            c.User.FirstName,
                            c.User.LastName,
                            c.User.Surename
                        } : null
                    })
                    .OrderBy(x => x.Class.Number)  // Сортировка по номеру
                    .ThenBy(x => x.Class.Letter)   // Затем по букве
                    .Select(x => new ClassDto
                    {
                        FullClassName = $"{x.Class.Number}{x.Class.Letter}",
                        Mentor = x.MentorUser != null
                            ? $"{x.MentorUser.LastName} {x.MentorUser.FirstName} {x.MentorUser.Surename}".Trim()
                            : "Не назначен",
                        WorkLoad = x.Class.WorkLoad,
                        Shift = x.Class.Shift ? 1 : 2
                    })
                    .ToListAsync();

                return Ok(classDtos);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "Ошибка сервера", error = ex.Message });
            }
        }

        // School.API/Controllers/ClassController.cs
        [HttpDelete("{fullClassName}")]
        public async Task<IActionResult> DeleteClass(string fullClassName)
        {
            try
            {
                // Получаем ID текущего пользователя из токена
                var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (string.IsNullOrEmpty(userIdClaim) || !int.TryParse(userIdClaim, out int currentUserId))
                {
                    return Unauthorized(new { message = "Не удалось определить пользователя" });
                }

                // Разбираем полное название класса (например "5А" -> number=5, letter="А")
                if (string.IsNullOrEmpty(fullClassName) || fullClassName.Length < 2)
                {
                    return BadRequest(new { message = "Некорректное название класса" });
                }

                // Первый символ(ы) - цифры, последний - буква
                string numberPart = "";
                string letterPart = fullClassName[fullClassName.Length - 1].ToString(); // Преобразуем char в string

                for (int i = 0; i < fullClassName.Length - 1; i++)
                {
                    if (char.IsDigit(fullClassName[i]))
                    {
                        numberPart += fullClassName[i];
                    }
                }

                if (!int.TryParse(numberPart, out int classNumber))
                {
                    return BadRequest(new { message = "Некорректный номер класса" });
                }

                // Находим класс по номеру и букве
                var classToDelete = await _context.Classes
                    .FirstOrDefaultAsync(c => c.Number == classNumber && c.Letter.ToString() == letterPart); // Преобразуем char в string для сравнения

                if (classToDelete == null)
                {
                    return NotFound(new { message = $"Класс {fullClassName} не найден" });
                }

                // Триггер в БД сам каскадно удалит все связанные записи
                _context.Classes.Remove(classToDelete);
                await _context.SaveChangesAsync();

                return Ok(new { message = "Класс успешно удален" });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "Ошибка сервера", error = ex.Message });
            }
        }
    }
}