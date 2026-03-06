using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using School.API.Data;
using School.API.Models.DTOs;
using School.API.Models.Entities;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace School.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class LessonController : ControllerBase
    {
        private readonly SchoolDbContext _context;

        public LessonController(SchoolDbContext context)
        {
            _context = context;
        }

        /// <summary>
        /// Получение списка всех уроков с нагрузкой для отображения в таблице
        /// </summary>
        [HttpGet("teacher-loads")]
        public async Task<ActionResult<IEnumerable<TeacherLoadDto>>> GetTeacherLoads()
        {
            // Загружаем все уроки с связанными данными
            var lessons = await _context.Lesson
                .Include(l => l.Class)
                .Include(l => l.UserSubject)
                    .ThenInclude(us => us.User)
                .Include(l => l.UserSubject)
                    .ThenInclude(us => us.Subject)
                .ToListAsync();

            // Загружаем нагрузку из StudyLoads для получения CountHours
            var studyLoads = await _context.StudyLoads
                .ToDictionaryAsync(sl => new { sl.ClassId, sl.SubjectId }, sl => sl.CountHours);

            // Группируем уроки по классу, предмету и учителю
            var result = lessons
                .GroupBy(l => new { l.ClassId, l.SubjectId, l.UserId })
                .Select(g =>
                {
                    var first = g.First();
                    var key = new { first.ClassId, first.SubjectId };

                    // Получаем норму часов из StudyLoads (если есть)
                    studyLoads.TryGetValue(key, out int weeklyHours);

                    return new TeacherLoadDto
                    {
                        ClassName = $"{first.Class.Number}{first.Class.Letter}",
                        TeacherName = $"{first.UserSubject.User.LastName} {first.UserSubject.User.FirstName} " +
                                      $"{first.UserSubject.User.Surename}",
                        SubjectName = first.UserSubject.Subject.Name,
                        Subgroup = first.SubgroupNumber > 0 ? $"Подгр. {first.SubgroupNumber}" : "",
                        // Используем CountHours из StudyLoads вместо количества записей
                        WeeklyHours = weeklyHours
                    };
                })
                .ToList();

            return Ok(result);
        }

        /// <summary>
        /// Получение информации о конкретном уроке по ID
        /// </summary>
        [HttpGet("{id}")]
        public async Task<ActionResult<Lesson>> GetLesson(int id)
        {
            var lesson = await _context.Lesson
                .Include(l => l.Class)
                .Include(l => l.UserSubject)
                    .ThenInclude(us => us.User)
                .Include(l => l.UserSubject)
                    .ThenInclude(us => us.Subject)
                .FirstOrDefaultAsync(l => l.Id == id);

            if (lesson == null)
            {
                return NotFound();
            }

            return Ok(lesson);
        }
    }
}