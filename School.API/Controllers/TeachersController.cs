using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using School.API.Data;
using School.API.Models.DTOs;
using School.API.Models.Entities;

namespace School.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class TeachersController : ControllerBase
    {
        private readonly SchoolDbContext _context;
        private readonly ILogger<TeachersController> _logger;

        // Предметы для учителя начальных классов
        private readonly List<int> _primarySchoolSubjectIds = new List<int>
        {
            9,   // Математика
            10,  // Белорусский язык
            11,  // Белорусская литература
            12,  // Русский язык
            13,  // Русская литература
            14,  // Человек и мир
            16,  // Трудовое обучение
            17,  // Изобразительное искусство
            20   // ОБЖ
        };

        // ID предмета ОБЖ
        private readonly int _obzhSubjectId = 20;

        public TeachersController(SchoolDbContext context, ILogger<TeachersController> logger)
        {
            _context = context;
            _logger = logger;
        }

        // GET: api/teachers/education
        [HttpGet("education")]
        public async Task<IActionResult> GetEducations()
        {
            var educations = await _context.Educations
                .Select(e => new { e.Id, e.Name })
                .ToListAsync();
            return Ok(educations);
        }

        // GET: api/teachers/roles
        [HttpGet("roles")]
        public async Task<IActionResult> GetTeacherRoles()
        {
            var roles = await _context.Roles
                .Where(r => r.Id == 4 || r.Id == 5) // Только учительские роли
                .Select(r => new { r.Id, r.Name })
                .ToListAsync();
            return Ok(roles);
        }

        // GET: api/teachers/subjects
        [HttpGet("subjects")]
        public async Task<IActionResult> GetAllSubjects()
        {
            var subjects = await _context.Subjects
                .OrderBy(s => s.Id)
                .Select(s => new { s.Id, s.Name })
                .ToListAsync();
            return Ok(subjects);
        }

        // POST: api/teachers
        [HttpPost]
        public async Task<IActionResult> CreateTeacher([FromBody] TeacherCreateDto teacherDto)
        {
            try
            {
                if (!ModelState.IsValid)
                {
                    return BadRequest(ModelState);
                }

                // Проверяем существование образования
                var education = await _context.Educations.FindAsync(teacherDto.EducationId);
                if (education == null)
                {
                    return BadRequest("Указанное образование не существует");
                }

                // Проверяем роль
                var role = await _context.Roles.FindAsync(teacherDto.RoleId);
                if (role == null || (role.Id != 4 && role.Id != 5))
                {
                    return BadRequest("Указана неверная роль");
                }

                // Проверяем уникальность логина, если он указан
                if (!string.IsNullOrEmpty(teacherDto.Login))
                {
                    var existingUser = await _context.Users
                        .FirstOrDefaultAsync(u => u.Login == teacherDto.Login);

                    if (existingUser != null)
                    {
                        return BadRequest("Пользователь с таким логином уже существует");
                    }
                }

                // Проверяем уникальность email, если он указан
                if (!string.IsNullOrEmpty(teacherDto.Email))
                {
                    var existingUser = await _context.Users
                        .FirstOrDefaultAsync(u => u.Email == teacherDto.Email);

                    if (existingUser != null)
                    {
                        return BadRequest("Пользователь с таким email уже существует");
                    }
                }

                // Проверяем уникальность телефона, если он указан
                if (!string.IsNullOrEmpty(teacherDto.PhoneNumber))
                {
                    var existingUser = await _context.Users
                        .FirstOrDefaultAsync(u => u.PhoneNumber == teacherDto.PhoneNumber);

                    if (existingUser != null)
                    {
                        return BadRequest("Пользователь с таким номером телефона уже существует");
                    }
                }

                // Преобразуем DateTime в DateOnly
                DateOnly dateOfBirth = DateOnly.FromDateTime(teacherDto.DateOfBirth);

                // Создаем пользователя
                var user = new User
                {
                    Login = teacherDto.Login,
                    HashPassword = teacherDto.HashPassword,
                    FirstName = teacherDto.FirstName,
                    LastName = teacherDto.LastName,
                    Surename = teacherDto.Surename,
                    Email = teacherDto.Email,
                    PhoneNumber = teacherDto.PhoneNumber,
                    DateOfBirth = dateOfBirth,
                    EducationId = teacherDto.EducationId,
                    RoleId = teacherDto.RoleId
                };

                _context.Users.Add(user);
                await _context.SaveChangesAsync();

                // Добавляем предметы учителя
                List<int> subjectIdsToAdd;

                if (teacherDto.RoleId == 4) // Учитель начальных классов
                {
                    subjectIdsToAdd = _primarySchoolSubjectIds;
                }
                else // Учитель-предметник
                {
                    if (teacherDto.SelectedSubjectIds == null || !teacherDto.SelectedSubjectIds.Any())
                    {
                        return BadRequest("Для учителя-предметника необходимо выбрать хотя бы один предмет");
                    }

                    // Копируем выбранные предметы
                    subjectIdsToAdd = new List<int>(teacherDto.SelectedSubjectIds);

                    // Добавляем ОБЖ, если его еще нет в списке
                    if (!subjectIdsToAdd.Contains(_obzhSubjectId))
                    {
                        subjectIdsToAdd.Add(_obzhSubjectId);
                    }
                }

                // Проверяем существование всех выбранных предметов
                var existingSubjects = await _context.Subjects
                    .Where(s => subjectIdsToAdd.Contains(s.Id))
                    .Select(s => s.Id)
                    .ToListAsync();

                if (existingSubjects.Count != subjectIdsToAdd.Count)
                {
                    var missingSubjects = subjectIdsToAdd.Except(existingSubjects).ToList();
                    return BadRequest($"Следующие предметы не найдены: {string.Join(", ", missingSubjects)}");
                }

                // Создаем записи UserSubject
                foreach (var subjectId in subjectIdsToAdd)
                {
                    var userSubject = new UserSubject
                    {
                        UserId = user.Id,
                        SubjectId = subjectId,
                        IsPrymary = true
                    };
                    _context.UserSubjects.Add(userSubject);
                }

                await _context.SaveChangesAsync();

                // Преобразуем DateOnly обратно в DateTime для ответа клиенту
                DateTime responseDateOfBirth = new DateTime(
                    user.DateOfBirth.Year,
                    user.DateOfBirth.Month,
                    user.DateOfBirth.Day
                );

                // Возвращаем информацию о созданном учителе
                var result = new
                {
                    user.Id,
                    user.Login,
                    user.FirstName,
                    user.LastName,
                    user.Surename,
                    DateOfBirth = responseDateOfBirth,
                    user.Email,
                    user.PhoneNumber,
                    Education = education.Name,
                    Role = role.Name,
                    Subjects = subjectIdsToAdd // Добавляем список предметов в ответ
                };

                return Ok(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Ошибка при создании учителя");
                return StatusCode(500, "Внутренняя ошибка сервера");
            }
        }
    }
}