using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using School.API.Data;
using School.API.Models.DTOs;
using School.API.Models.Entities;

namespace School.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class SubjectController : ControllerBase
    {
        private readonly SchoolDbContext _context;

        public SubjectController(SchoolDbContext context)
        {
            _context = context;
        }

        // GET: api/subjects
        [HttpGet]
        public async Task<ActionResult<IEnumerable<SubjectDto>>> GetSubjects()
        {
            var subjects = await _context.Subjects
                .Select(s => new SubjectDto
                {
                    Id = s.Id,
                    Name = s.Name
                })
                .ToListAsync();

            return Ok(subjects);
        }

        // GET: api/subjects/{id}
        [HttpGet("{id}")]
        public async Task<ActionResult<SubjectDto>> GetSubject(int id)
        {
            var subject = await _context.Subjects
                .Where(s => s.Id == id)
                .Select(s => new SubjectDto
                {
                    Id = s.Id,
                    Name = s.Name
                })
                .FirstOrDefaultAsync();

            if (subject == null)
            {
                return NotFound();
            }

            return Ok(subject);
        }

        [HttpGet("studyloads")]
        public async Task<ActionResult<IEnumerable<StudyLoadDto>>> GetStudyLoads()
        {
            // Берем существующие нагрузки
            var studyLoads = await _context.StudyLoads
                .Include(sl => sl.Subject)
                .Include(sl => sl.Class)
                .Select(sl => new StudyLoadDto
                {
                    SubjectId = sl.SubjectId,
                    SubjectName = sl.Subject.Name,
                    ClassNumber = sl.Class.Number,  // Берем номер класса
                    Hours = sl.CountHours
                })
                .ToListAsync();

            // Группируем по SubjectId и ClassNumber (чтобы не было дубликатов)
            var distinctLoads = studyLoads
                .GroupBy(l => new { l.SubjectId, l.ClassNumber })
                .Select(g => g.First())  // Берем первый (часы одинаковые для параллели)
                .ToList();

            return Ok(distinctLoads);
        }
        [HttpPost("save-studyloads")]
        public async Task<IActionResult> SaveStudyLoads([FromBody] List<StudyLoadSaveDto> loads)
        {
            using var transaction = await _context.Database.BeginTransactionAsync();

            try
            {
                // ========== ШАГ 1: Очищаем таблицу Lesson (старое расписание) ==========
                var allLessons = await _context.Lesson.ToListAsync();
                if (allLessons.Any())
                {
                    _context.Lesson.RemoveRange(allLessons);
                }

                // ========== ШАГ 2: Очищаем таблицу StudyLoads (старые нагрузки) ==========
                var allStudyLoads = await _context.StudyLoads.ToListAsync();
                if (allStudyLoads.Any())
                {
                    _context.StudyLoads.RemoveRange(allStudyLoads);
                }

                await _context.SaveChangesAsync();

                // ========== ШАГ 3: Создаем новые StudyLoads ==========
                var allClasses = await _context.Classes.ToListAsync();

                foreach (var load in loads)
                {
                    // Находим все классы этой параллели (1а, 1б, 1в...)
                    var classesInParallel = allClasses.Where(c => c.Number == load.ClassNumber).ToList();

                    // Создаем новые записи для КАЖДОГО класса в параллели
                    foreach (var classEntity in classesInParallel)
                    {
                        _context.StudyLoads.Add(new StudyLoads
                        {
                            ClassId = classEntity.Id,
                            SubjectId = load.SubjectId,
                            CountHours = load.Hours
                        });
                    }
                }

                await _context.SaveChangesAsync();
                await transaction.CommitAsync();

                return Ok(new
                {
                    message = "Данные успешно сохранены",
                    lessonsCleared = allLessons.Count,
                    studyLoadsCleared = allStudyLoads.Count,
                    studyLoadsCreated = loads.Sum(l => allClasses.Count(c => c.Number == l.ClassNumber))
                });
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                return BadRequest(new { error = ex.Message });
            }
        }
    }
}
