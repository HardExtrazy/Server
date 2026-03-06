using Microsoft.EntityFrameworkCore;
using School.API.Data;
using School.API.Models.DTOs;
using School.API.Models.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace School.API.Services
{
    public class SubjectDistributionService
    {
        private readonly SchoolDbContext _context;

        // Роли, исключая воспитателей (roleId = 4)
        private readonly int[] ALLOWED_ROLES = { 5, 3, 2, 1 };

        // Предметы, которые ведутся учителями-предметниками во всех классах
        private readonly HashSet<string> _subjectTeacherAllGrades = new HashSet<string>
        {
            "Иностранный язык",
            "Физкультура",
            "Музыка"
        };

        // Предметы с подгруппами
        private readonly HashSet<string> _subgroupSubjects = new HashSet<string>
        {
            "Иностранный язык",
            "Трудовое обучение",
            "Допризывная и медицинская подготовка"
        };

        // Группы связанных предметов
        private readonly Dictionary<string, List<string>> _subjectGroups = new Dictionary<string, List<string>>
        {
            { "Русский", new List<string> { "Русский язык", "Русская литература" } },
            { "Белорусский", new List<string> { "Белорусский язык", "Белорусская литература" } }
        };

        public SubjectDistributionService(SchoolDbContext context)
        {
            _context = context;
        }

        public async Task<SubjectDistributionDto> DistributeSubjectTeachers()
        {
            var result = new SubjectDistributionDto();

            // 1. Получаем всех учителей
            var teachers = await GetTeachers();

            // 2. Получаем текущие уроки для подсчёта нагрузки
            var existingLessons = await _context.Lesson
                .Include(l => l.Class)
                .Include(l => l.UserSubject).ThenInclude(us => us.Subject)
                .ToListAsync();

            foreach (var teacher in teachers)
            {
                teacher.CurrentLoad = existingLessons.Count(l => l.UserId == teacher.Id);
            }

            // 3. Получаем нагрузку из StudyLoads
            var subjectLoads = await GetSubjectLoads();

            // 4. Удаляем старые уроки
            await RemoveOldLessons(subjectLoads);

            // 5. Отделяем ОБЖ
            var obzhLoads = subjectLoads.Where(s => s.SubjectName == "ОБЖ").ToList();
            var otherLoads = subjectLoads.Where(s => s.SubjectName != "ОБЖ").ToList();

            // 6. Группируем связанные предметы
            var groupedSubjects = GroupRelatedSubjects(otherLoads);

            // 7. Сортируем группы по часам (от меньшего к большему)
            var sortedGroups = groupedSubjects.OrderBy(g => g.Value.Sum(s => s.TotalHours)).ToList();

            // 8. Распределяем все группы кроме ОБЖ
            foreach (var group in sortedGroups)
            {
                await DistributeSubjectGroup(group.Key, group.Value, teachers, result);
            }

            // 9. Распределяем ОБЖ
            if (obzhLoads.Any())
            {
                await DistributeOBZH(obzhLoads, teachers, result);
            }

            // 10. Сохраняем
            await SaveLessons(result.AssignedLessons, teachers);

            result.Success = true;
            result.Message = "Распределение выполнено";
            FillTeacherLoads(teachers, result, existingLessons);

            return result;
        }

        private async Task<List<TeacherInfo>> GetTeachers()
        {
            var users = await _context.Users
                .Where(u => ALLOWED_ROLES.Contains(u.RoleId))
                .Include(u => u.UserSubjects).ThenInclude(us => us.Subject)
                .ToListAsync();

            var classTeacherIds = await _context.Classes
                .Where(c => c.Mentor.HasValue)
                .Select(c => c.Mentor.Value)
                .Distinct()
                .ToListAsync();

            var teachers = new List<TeacherInfo>();

            foreach (var user in users.Where(u => u.UserSubjects?.Any() == true))
            {
                teachers.Add(new TeacherInfo
                {
                    Id = user.Id,
                    FullName = $"{user.LastName} {user.FirstName} {user.Surename}".Trim(),
                    IsClassTeacher = classTeacherIds.Contains(user.Id),
                    RoleId = user.RoleId,
                    MaxLoad = classTeacherIds.Contains(user.Id) ? 31 : 36,
                    Subjects = user.UserSubjects.Select(us => new TeacherSubject
                    {
                        SubjectId = us.SubjectId,
                        SubjectName = us.Subject?.Name ?? "",
                        IsPrimary = us.IsPrymary
                    }).ToList(),
                    AssignedSubjects = new HashSet<int>()
                });
            }

            return teachers.OrderBy(t => t.CurrentLoad).ToList();
        }

        private async Task<List<SubjectLoadInfo>> GetSubjectLoads()
        {
            var studyLoads = await _context.StudyLoads
                .Include(sl => sl.Subject)
                .Include(sl => sl.Class)
                .Where(sl => sl.CountHours > 0)
                .ToListAsync();

            return studyLoads
                .GroupBy(sl => new { sl.SubjectId, sl.Subject.Name })
                .Select(group => new SubjectLoadInfo
                {
                    SubjectId = group.Key.SubjectId,
                    SubjectName = group.Key.Name,
                    TotalHours = group.Sum(sl => sl.CountHours),
                    HasSubgroups = _subgroupSubjects.Contains(group.Key.Name),
                    Classes = group
                        .Where(sl => _subjectTeacherAllGrades.Contains(group.Key.Name) || sl.Class.Number >= 5)
                        .Select(sl => new ClassLoadInfo
                        {
                            ClassId = sl.ClassId,
                            ClassNumber = sl.Class.Number,
                            ClassLetter = sl.Class.Letter.ToString(),
                            Hours = sl.CountHours
                        }).ToList()
                })
                .Where(sl => sl.Classes.Any())
                .ToList();
        }

        private async Task RemoveOldLessons(List<SubjectLoadInfo> newLoads)
        {
            var subjectIds = newLoads.Select(s => s.SubjectId).ToHashSet();
            var allClasses = await _context.Classes.ToListAsync();

            var primaryClassIds = allClasses.Where(c => c.Number <= 4).Select(c => c.Id).ToHashSet();
            var secondaryClassIds = allClasses.Where(c => c.Number >= 5).Select(c => c.Id).ToHashSet();

            var specialSubjects = (await _context.Subjects
            .Where(s => _subjectTeacherAllGrades.Contains(s.Name))
            .Select(s => s.Id)
            .ToListAsync())
            .ToHashSet();

            var lessonsToRemove = await _context.Lesson
                .Where(l =>
                    (secondaryClassIds.Contains(l.ClassId) && subjectIds.Contains(l.SubjectId)) ||
                    (primaryClassIds.Contains(l.ClassId) && specialSubjects.Contains(l.SubjectId) && subjectIds.Contains(l.SubjectId))
                ).ToListAsync();

            if (lessonsToRemove.Any())
            {
                _context.Lesson.RemoveRange(lessonsToRemove);
                await _context.SaveChangesAsync();
            }
        }

        private Dictionary<string, List<SubjectLoadInfo>> GroupRelatedSubjects(List<SubjectLoadInfo> subjects)
        {
            var grouped = new Dictionary<string, List<SubjectLoadInfo>>();
            var processed = new HashSet<int>();

            foreach (var subject in subjects.Where(s => !processed.Contains(s.SubjectId)))
            {
                var groupName = _subjectGroups.Keys.FirstOrDefault(g => _subjectGroups[g].Contains(subject.SubjectName))
                              ?? subject.SubjectName;

                if (!grouped.ContainsKey(groupName))
                    grouped[groupName] = new List<SubjectLoadInfo>();

                grouped[groupName].Add(subject);
                processed.Add(subject.SubjectId);

                if (_subjectGroups.ContainsKey(groupName))
                {
                    foreach (var related in subjects.Where(s =>
                        _subjectGroups[groupName].Contains(s.SubjectName) &&
                        !processed.Contains(s.SubjectId)))
                    {
                        grouped[groupName].Add(related);
                        processed.Add(related.SubjectId);
                    }
                }
            }

            return grouped;
        }

        private async Task DistributeSubjectGroup(string groupName, List<SubjectLoadInfo> subjectLoads,
            List<TeacherInfo> teachers, SubjectDistributionDto result)
        {
            var classes = subjectLoads
                .SelectMany(s => s.Classes)
                .GroupBy(c => c.ClassId)
                .Select(g => g.First())
                .OrderBy(c => c.ClassNumber)
                .ToList();

            foreach (var classInfo in classes)
            {
                var classSubjects = subjectLoads
                    .SelectMany(s => s.Classes.Where(c => c.ClassId == classInfo.ClassId))
                    .ToList();

                if (!classSubjects.Any()) continue;

                if (classSubjects.Any(cs => subjectLoads.First(s => s.Classes.Contains(cs)).HasSubgroups))
                {
                    await DistributeSubgroupClass(classInfo, classSubjects, subjectLoads, teachers, result);
                }
                else
                {
                    DistributeRegularClass(classInfo, classSubjects, subjectLoads, teachers, result);
                }

                teachers = teachers.OrderBy(t => t.CurrentLoad).ToList();
            }
        }

        private void DistributeRegularClass(ClassLoadInfo classInfo, List<ClassLoadInfo> classSubjects,
            List<SubjectLoadInfo> subjectLoads, List<TeacherInfo> teachers, SubjectDistributionDto result)
        {
            var subjectIds = classSubjects.Select(cs =>
                subjectLoads.First(s => s.Classes.Contains(cs)).SubjectId).ToList();
            var subjectNames = classSubjects.Select(cs =>
                subjectLoads.First(s => s.Classes.Contains(cs)).SubjectName).ToList();
            var totalHours = classSubjects.Sum(cs => cs.Hours);

            var isRelatedGroup = subjectIds.Count > 1 && _subjectGroups.Values.Any(g =>
                g.Intersect(subjectNames).Count() == subjectNames.Count);

            var primaryTeachers = teachers
                .Where(t => subjectIds.All(sid => t.Subjects.Any(s => s.SubjectId == sid && s.IsPrimary)))
                .OrderBy(t => t.CurrentLoad)
                .ToList();

            // Пытаемся найти одного учителя на все часы
            var selectedTeacher = primaryTeachers.FirstOrDefault(t => t.CurrentLoad + totalHours <= t.MaxLoad);
            var selectedType = "основной";

            if (selectedTeacher == null && !isRelatedGroup && primaryTeachers.Any())
            {
                // Распределяем между основными учителями
                var remainingHours = totalHours;
                foreach (var teacher in primaryTeachers.Where(t => t.CurrentLoad < t.MaxLoad))
                {
                    if (remainingHours <= 0) break;

                    var availableHours = teacher.MaxLoad - teacher.CurrentLoad;
                    var hoursToTake = Math.Min(availableHours, remainingHours);

                    teacher.CurrentLoad += hoursToTake;
                    subjectIds.ForEach(sid => teacher.AssignedSubjects.Add(sid));

                    classSubjects.ForEach(cs =>
                    {
                        var subjectLoad = subjectLoads.First(s => s.Classes.Contains(cs));
                        result.AssignedLessons.Add(new AssignedLessonDto
                        {
                            ClassName = $"{classInfo.ClassNumber}{classInfo.ClassLetter}",
                            SubjectName = subjectLoad.SubjectName,
                            TeacherName = teacher.FullName,
                            Hours = cs.Hours,
                            IsPrimary = teacher.Subjects.First(s => s.SubjectId == subjectLoad.SubjectId).IsPrimary
                        });
                    });

                    remainingHours -= hoursToTake;
                }

                if (remainingHours <= 0) return;
            }

            if (selectedTeacher == null)
            {
                // Ищем любого учителя на все часы
                selectedTeacher = teachers
                    .Where(t => subjectIds.All(sid => t.Subjects.Any(s => s.SubjectId == sid)))
                    .FirstOrDefault(t => t.CurrentLoad + totalHours <= t.MaxLoad);
                selectedType = "дополнительный";
            }

            if (selectedTeacher != null)
            {
                selectedTeacher.CurrentLoad += totalHours;
                subjectIds.ForEach(sid => selectedTeacher.AssignedSubjects.Add(sid));

                classSubjects.ForEach(cs =>
                {
                    var subjectLoad = subjectLoads.First(s => s.Classes.Contains(cs));
                    result.AssignedLessons.Add(new AssignedLessonDto
                    {
                        ClassName = $"{classInfo.ClassNumber}{classInfo.ClassLetter}",
                        SubjectName = subjectLoad.SubjectName,
                        TeacherName = selectedTeacher.FullName,
                        Hours = cs.Hours,
                        IsPrimary = selectedTeacher.Subjects.First(s => s.SubjectId == subjectLoad.SubjectId).IsPrimary
                    });
                });
            }
            else
            {
                result.Warnings.Add($"❌ Класс {classInfo.ClassNumber}{classInfo.ClassLetter}: " +
                    $"нет учителя для [{string.Join(", ", subjectNames)}] ({totalHours} ч)");
            }
        }

        private async Task DistributeSubgroupClass(ClassLoadInfo classInfo, List<ClassLoadInfo> classSubjects,
            List<SubjectLoadInfo> subjectLoads, List<TeacherInfo> teachers, SubjectDistributionDto result)
        {
            var subjectIds = classSubjects.Select(cs =>
                subjectLoads.First(s => s.Classes.Contains(cs)).SubjectId).ToList();
            var subjectNames = classSubjects.Select(cs =>
                subjectLoads.First(s => s.Classes.Contains(cs)).SubjectName).ToList();
            var hoursPerSubgroup = classSubjects.First().Hours;

            var candidates = teachers
                .Where(t => subjectIds.All(sid => t.Subjects.Any(s => s.SubjectId == sid)))
                .Where(t => t.CurrentLoad + hoursPerSubgroup <= t.MaxLoad)
                .OrderBy(t => t.CurrentLoad)
                .ToList();

            var selected = new List<TeacherInfo>();

            // Сначала основных, потом дополнительных
            selected.AddRange(candidates.Where(t =>
                subjectIds.All(sid => t.Subjects.Any(s => s.SubjectId == sid && s.IsPrimary))).Take(2));

            if (selected.Count < 2)
            {
                selected.AddRange(candidates.Where(t => !selected.Contains(t)).Take(2 - selected.Count));
            }

            if (selected.Count < 2)
            {
                result.Warnings.Add($"❌ Класс {classInfo.ClassNumber}{classInfo.ClassLetter}: " +
                    $"не хватает учителей для [{string.Join(", ", subjectNames)}]");
                return;
            }

            for (int i = 0; i < 2; i++)
            {
                var teacher = selected[i];
                teacher.CurrentLoad += hoursPerSubgroup;
                subjectIds.ForEach(sid => teacher.AssignedSubjects.Add(sid));

                foreach (var cs in classSubjects)
                {
                    var subjectLoad = subjectLoads.First(s => s.Classes.Contains(cs));
                    result.AssignedLessons.Add(new AssignedLessonDto
                    {
                        ClassName = $"{classInfo.ClassNumber}{classInfo.ClassLetter}",
                        SubjectName = subjectLoad.SubjectName,
                        TeacherName = teacher.FullName,
                        Hours = hoursPerSubgroup,
                        SubgroupNumber = i + 1,
                        IsPrimary = teacher.Subjects.First(s => s.SubjectId == subjectLoad.SubjectId).IsPrimary
                    });
                }
            }
        }

        private async Task DistributeOBZH(List<SubjectLoadInfo> obzhLoads, List<TeacherInfo> teachers,
            SubjectDistributionDto result)
        {
            var obzhTeachers = teachers.Where(t => t.Subjects.Any(s => s.SubjectName == "ОБЖ")).ToList();
            if (!obzhTeachers.Any())
            {
                result.Warnings.Add("❌ Нет учителей для ОБЖ");
                return;
            }

            var classes = obzhLoads.SelectMany(s => s.Classes).OrderBy(c => c.ClassNumber).ToList();

            foreach (var classInfo in classes)
            {
                var teacher = obzhTeachers
                    .Where(t => t.CurrentLoad + classInfo.Hours <= t.MaxLoad)
                    .OrderBy(t => t.CurrentLoad)
                    .FirstOrDefault();

                if (teacher == null)
                {
                    result.Warnings.Add($"❌ Класс {classInfo.ClassNumber}{classInfo.ClassLetter}: нет учителя для ОБЖ");
                    continue;
                }

                teacher.CurrentLoad += classInfo.Hours;
                teacher.AssignedSubjects.Add(obzhLoads.First().SubjectId);

                result.AssignedLessons.Add(new AssignedLessonDto
                {
                    ClassName = $"{classInfo.ClassNumber}{classInfo.ClassLetter}",
                    SubjectName = "ОБЖ",
                    TeacherName = teacher.FullName,
                    Hours = classInfo.Hours,
                    IsPrimary = teacher.Subjects.First(s => s.SubjectName == "ОБЖ").IsPrimary
                });

                obzhTeachers = obzhTeachers.OrderBy(t => t.CurrentLoad).ToList();
            }
        }

        private async Task SaveLessons(List<AssignedLessonDto> lessons, List<TeacherInfo> teachers)
        {
            foreach (var lesson in lessons)
            {
                var classEntity = await FindClass(lesson.ClassName);
                if (classEntity == null) continue;

                var teacher = teachers.FirstOrDefault(t => t.FullName == lesson.TeacherName);
                if (teacher == null) continue;

                var subject = await _context.Subjects.FirstOrDefaultAsync(s => s.Name == lesson.SubjectName);
                if (subject == null) continue;

                _context.Lesson.Add(new Lesson
                {
                    ClassId = classEntity.Id,
                    UserId = teacher.Id,
                    SubjectId = subject.Id,
                    SubgroupNumber = lesson.SubgroupNumber ?? 0
                });
            }

            await _context.SaveChangesAsync();
        }

        private async Task<Class> FindClass(string className)
        {
            var number = int.Parse(new string(className.TakeWhile(char.IsDigit).ToArray()));
            var letter = new string(className.SkipWhile(char.IsDigit).ToArray());

            return await _context.Classes
                .FirstOrDefaultAsync(c => c.Number == number &&
                    c.Letter == (letter.Length > 0 ? letter[0] : ' '));
        }

        private void FillTeacherLoads(List<TeacherInfo> teachers, SubjectDistributionDto result, List<Lesson> existingLessons)
        {
            foreach (var t in teachers)
            {
                var teacherSubjects = existingLessons
                    .Where(l => l.UserId == t.Id)
                    .Select(l => l.UserSubject?.Subject?.Name)
                    .Where(n => n != null)
                    .Distinct()
                    .ToList();

                var assignedSubjects = result.AssignedLessons
                    .Where(l => l.TeacherName == t.FullName)
                    .Select(l => l.SubjectName)
                    .Distinct()
                    .ToList();

                result.TeacherLoads.Add(new TeacherLoadResultDto
                {
                    TeacherId = t.Id,
                    TeacherName = t.FullName,
                    IsClassTeacher = t.IsClassTeacher,
                    CurrentLoad = t.CurrentLoad,
                    MaxLoad = t.MaxLoad,
                    Subjects = teacherSubjects.Concat(assignedSubjects).Distinct()
                        .Select(name => new SubjectInfoDto
                        {
                            SubjectName = name,
                            IsPrimary = t.Subjects.FirstOrDefault(s => s.SubjectName == name)?.IsPrimary ?? false
                        }).ToList()
                });
            }
        }

        #region Вспомогательные классы
        private class TeacherInfo
        {
            public int Id { get; set; }
            public string FullName { get; set; }
            public bool IsClassTeacher { get; set; }
            public int RoleId { get; set; }
            public int CurrentLoad { get; set; }
            public int MaxLoad { get; set; }
            public List<TeacherSubject> Subjects { get; set; }
            public HashSet<int> AssignedSubjects { get; set; }
        }

        private class TeacherSubject
        {
            public int SubjectId { get; set; }
            public string SubjectName { get; set; }
            public bool IsPrimary { get; set; }
        }

        private class SubjectLoadInfo
        {
            public int SubjectId { get; set; }
            public string SubjectName { get; set; }
            public int TotalHours { get; set; }
            public bool HasSubgroups { get; set; }
            public List<ClassLoadInfo> Classes { get; set; }
        }

        private class ClassLoadInfo
        {
            public int ClassId { get; set; }
            public int ClassNumber { get; set; }
            public string ClassLetter { get; set; }
            public int Hours { get; set; }
        }
        #endregion
    }
}