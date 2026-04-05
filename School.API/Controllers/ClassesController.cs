using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using School.API.Data;
using School.API.Models.DTOs;
using School.API.Models.Entities;

namespace School.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class ClassesController : ControllerBase
    {
        private readonly SchoolDbContext _context;
        private readonly ILogger<ClassesController> _logger;

        public ClassesController(SchoolDbContext context, ILogger<ClassesController> logger)
        {
            _context = context;
            _logger = logger;
        }

        // GET: api/classes/numbers
        [HttpGet("numbers")]
        public IActionResult GetClassNumbers()
        {
            var numbers = Enumerable.Range(1, 11).Select(i => new { Id = i, Name = i.ToString() });
            return Ok(numbers);
        }

        // GET: api/classes/letters
        [HttpGet("letters")]
        public IActionResult GetClassLetters()
        {
            // Буквы от A до Z (латиница)
            var letters = new List<string>();
            for (char c = 'A'; c <= 'Z'; c++)
            {
                letters.Add(c.ToString());
            }

            var result = letters.Select(l => new { Id = l, Name = l });
            return Ok(result);
        }

        // GET: api/classes/available-mentors?classNumber=5
        [HttpGet("available-mentors")]
        public async Task<IActionResult> GetAvailableMentors(int classNumber)
        {
            try
            {
                // Определяем роль в зависимости от номера класса
                int roleId = classNumber >= 1 && classNumber <= 4 ? 4 : 5;

                // Получаем IDs учителей, которые уже являются классными руководителями
                var busyMentorIds = await _context.Classes
                    .Where(c => c.Mentor != null)
                    .Select(c => c.Mentor)
                    .ToListAsync();

                // Получаем доступных учителей
                var availableMentors = await _context.Users
                    .Where(u => u.RoleId == roleId && !busyMentorIds.Contains(u.Id))
                    .Select(u => new
                    {
                        u.Id,
                        FullName = u.LastName + " " + u.FirstName + " " + (u.Surename ?? "")
                    })
                    .ToListAsync();

                return Ok(availableMentors);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Ошибка при получении доступных классных руководителей");
                return StatusCode(500, "Внутренняя ошибка сервера");
            }
        }

        // GET: api/classes/check-unique
        [HttpGet("check-unique")]
        public async Task<IActionResult> CheckClassUnique(int number, string letter)
        {
            try
            {
                // Конвертируем string в char для сравнения с БД
                char letterChar = letter[0]; // Берем первый символ

                var exists = await _context.Classes
                    .AnyAsync(c => c.Number == number && c.Letter == letterChar);

                return Ok(new { IsUnique = !exists });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Ошибка при проверке уникальности класса");
                return StatusCode(500, "Внутренняя ошибка сервера");
            }
        }

        // POST: api/classes
        [HttpPost]
        public async Task<IActionResult> CreateClass([FromBody] ClassCreateDto classDto)
        {
            try
            {
                if (!ModelState.IsValid)
                {
                    return BadRequest(ModelState);
                }

                // Конвертируем string в char для сохранения в БД
                char letterChar = classDto.Letter[0]; // Берем первый символ

                // Проверяем уникальность класса (Number + Letter)
                var existingClass = await _context.Classes
                    .FirstOrDefaultAsync(c => c.Number == classDto.Number && c.Letter == letterChar);

                if (existingClass != null)
                {
                    return BadRequest($"Класс {classDto.Number}{classDto.Letter} уже существует");
                }

                // Если выбран mentor, проверяем его существование и доступность
                if (classDto.MentorId.HasValue)
                {
                    var mentor = await _context.Users.FindAsync(classDto.MentorId.Value);
                    if (mentor == null)
                    {
                        return BadRequest("Указанный классный руководитель не найден");
                    }

                    // Проверяем, не является ли он уже классным руководителем
                    var isMentorBusy = await _context.Classes
                        .AnyAsync(c => c.Mentor == classDto.MentorId.Value);

                    if (isMentorBusy)
                    {
                        return BadRequest("Этот учитель уже является классным руководителем");
                    }

                    // Проверяем соответствие роли номеру класса
                    int expectedRoleId = classDto.Number >= 1 && classDto.Number <= 4 ? 4 : 5;
                    if (mentor.RoleId != expectedRoleId)
                    {
                        return BadRequest($"Для {classDto.Number} класса нужен {(expectedRoleId == 4 ? "учитель начальных классов" : "учитель-предметник")}");
                    }
                }

                // Создаем класс
                var newClass = new Class
                {
                    Number = classDto.Number,
                    Letter = letterChar, // Сохраняем как char
                    Mentor = classDto.MentorId,
                    Shift = classDto.IsFirstShift,
                    WorkLoad = classDto.WorkLoad
                };

                _context.Classes.Add(newClass);
                await _context.SaveChangesAsync();

                // Для ответа конвертируем обратно в string
                var result = new
                {
                    newClass.Id,
                    newClass.Number,
                    Letter = newClass.Letter.ToString(), // char -> string для клиента
                    newClass.Mentor,
                    Shift = newClass.Shift,
                    newClass.WorkLoad
                };

                return Ok(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Ошибка при создании класса");
                return StatusCode(500, "Внутренняя ошибка сервера");
            }
        }
    }
}