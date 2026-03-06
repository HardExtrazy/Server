using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using School.API.Data;
using School.API.Models.DTOs;
using School.API.Models.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace School.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class LessonGenerationController : ControllerBase
    {
        private readonly SchoolDbContext _context;

        public LessonGenerationController(SchoolDbContext context)
        {
            _context = context;
        }

        /// <summary>
        /// Генерация уроков для начальной школы (1-4 классы)
        /// Сначала очищается таблица расписания, затем создаются уроки
        /// Если CountHours = 0, урок удаляется (если существовал)
        /// </summary>
        [HttpPost("primary")]
        public async Task<ActionResult<LessonGenerationDto>> GeneratePrimaryLessons()
        {
            // Создаем объект для результата
            var result = new LessonGenerationDto
            {
                Success = false,
                LessonsCreated = 0,
                LessonsDeleted = 0,
                Warnings = new List<string>(),
                Errors = new List<string>(),
                CreatedLessons = new List<GeneratedLessonInfoDto>()
            };

            try
            {
                // ========== ШАГ 1: Очищаем таблицу расписания ==========
                var allScheduals = await _context.Scheduals.ToListAsync();
                if (allScheduals.Any())
                {
                    _context.Scheduals.RemoveRange(allScheduals);
                    result.LessonsDeleted = allScheduals.Count;
                    await _context.SaveChangesAsync();
                }

                // ========== ШАГ 2: Получаем классы начальной школы (1-4) ==========
                var primaryClasses = await _context.Classes
                    .Where(c => c.Number >= 1 && c.Number <= 4)
                    .Include(c => c.User)
                    .ToListAsync();

                if (!primaryClasses.Any())
                {
                    result.Message = "Не найдены классы начальной школы (1-4)";
                    return Ok(result);
                }

                // ========== ШАГ 3: Получаем предметы начальной школы ==========
                var primarySubjectNames = new[]
                {
                    "Белорусский язык",
                    "Белорусская литература",
                    "Русский язык",
                    "Русская литература",
                    "Математика",
                    "Человек и мир",
                    "Изобразительное искусство",
                    "Трудовое обучение",
                    "ОБЖ"
                };

                var primarySubjects = await _context.Subjects
                    .Where(s => primarySubjectNames.Contains(s.Name))
                    .ToDictionaryAsync(s => s.Id, s => s.Name);

                if (!primarySubjects.Any())
                {
                    result.Message = "Предметы не найдены";
                    return Ok(result);
                }

                // ========== ШАГ 4: Получаем нагрузку (CountHours) из таблицы StudyLoads ==========
                var studyLoads = await _context.StudyLoads
                    .Where(sl => primaryClasses.Select(c => c.Id).Contains(sl.ClassId) &&
                                primarySubjects.Keys.Contains(sl.SubjectId))
                    .ToListAsync();

                // Создаем словарь для быстрого доступа к нагрузке
                var studyLoadsDict = studyLoads.ToDictionary(
                    sl => new { ClassId = sl.ClassId, SubjectId = sl.SubjectId },
                    sl => sl.CountHours
                );

                // ========== ШАГ 5: Получаем все существующие уроки для начальной школы ==========
                var existingLessons = await _context.Lesson
                    .Where(l => primaryClasses.Select(c => c.Id).Contains(l.ClassId) &&
                               primarySubjects.Keys.Contains(l.SubjectId))
                    .ToListAsync();

                // Создаем словарь для быстрого доступа к существующим урокам
                var lessonsByKey = existingLessons
                    .GroupBy(l => new { ClassId = l.ClassId, SubjectId = l.SubjectId })
                    .ToDictionary(g => g.Key, g => g.FirstOrDefault());

                // ========== ШАГ 6: Синхронизируем уроки ==========
                foreach (var classEntity in primaryClasses)
                {
                    foreach (var subject in primarySubjects)
                    {
                        var key = new { ClassId = classEntity.Id, SubjectId = subject.Key };

                        // Получаем норму часов из StudyLoads (если есть)
                        studyLoadsDict.TryGetValue(key, out int requiredHours);

                        // Проверяем, существует ли уже урок
                        lessonsByKey.TryGetValue(key, out var existingLesson);

                        // Случай 1: Норма часов = 0 - нужно удалить урок, если он существует
                        if (requiredHours == 0)
                        {
                            if (existingLesson != null)
                            {
                                _context.Lesson.Remove(existingLesson);
                                result.LessonsDeleted++;
                                result.Warnings.Add(
                                    $"Удален урок по предмету '{subject.Value}' в классе {classEntity.Number}{classEntity.Letter} (норма часов = 0)"
                                );
                            }
                            continue;
                        }

                        // Случай 2: Урок не существует - создаем новый
                        if (existingLesson == null)
                        {
                            var lesson = new Lesson
                            {
                                ClassId = classEntity.Id,
                                UserId = classEntity.Mentor.Value,
                                SubjectId = subject.Key,
                                SubgroupNumber = 0
                            };

                            _context.Lesson.Add(lesson);

                            result.CreatedLessons.Add(new GeneratedLessonInfoDto
                            {
                                ClassName = $"{classEntity.Number}{classEntity.Letter}",
                                TeacherName = classEntity.User?.FirstName + " " + classEntity.User?.LastName,
                                SubjectName = subject.Value,
                                RequiredHours = requiredHours,
                                ExistingLessons = 0,
                                CreatedLessons = 1,
                                SubgroupNumber = null
                            });

                            result.LessonsCreated++;
                        }
                        // Случай 3: Урок существует - обновляем (если нужно)
                        else
                        {
                            // Здесь можно обновить учителя или другие поля
                            // Например, если mentor изменился:
                            if (existingLesson.UserId != classEntity.Mentor.Value)
                            {
                                existingLesson.UserId = classEntity.Mentor.Value;
                            }

                            result.CreatedLessons.Add(new GeneratedLessonInfoDto
                            {
                                ClassName = $"{classEntity.Number}{classEntity.Letter}",
                                TeacherName = classEntity.User?.FirstName + " " + classEntity.User?.LastName,
                                SubjectName = subject.Value,
                                RequiredHours = requiredHours,
                                ExistingLessons = 1,
                                CreatedLessons = 0,
                                SubgroupNumber = null
                            });
                        }
                    }
                }

                // ========== ШАГ 7: Сохраняем изменения ==========
                if (result.LessonsCreated > 0 || result.LessonsDeleted > 0)
                {
                    await _context.SaveChangesAsync();
                    result.Success = true;

                    if (result.LessonsCreated > 0 && result.LessonsDeleted > 0)
                    {
                        result.Message = $"Очищено расписание (удалено записей: {result.LessonsDeleted - allScheduals.Count}), создано уроков: {result.LessonsCreated}";
                    }
                    else if (result.LessonsCreated > 0)
                    {
                        result.Message = $"Создано {result.LessonsCreated} уроков для начальной школы";
                    }
                    else if (result.LessonsDeleted > 0)
                    {
                        result.Message = $"Очищено расписание (удалено {result.LessonsDeleted} записей)";
                    }
                }
                else
                {
                    result.Message = "Нет изменений";
                    result.Success = true;
                }

                return Ok(result);
            }
            catch (Exception ex)
            {
                result.Message = $"Ошибка: {ex.Message}";
                result.Errors.Add(ex.ToString());
                return StatusCode(500, result);
            }
        }
    }
}