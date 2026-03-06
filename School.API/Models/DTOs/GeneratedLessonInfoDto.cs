namespace School.API.Models.DTOs
{
    public class GeneratedLessonInfoDto
    {
        public string ClassName { get; set; } = string.Empty;
        public string TeacherName { get; set; } = string.Empty;
        public string SubjectName { get; set; } = string.Empty;
        public int RequiredHours { get; set; }
        public int ExistingLessons { get; set; }
        public int CreatedLessons { get; set; }
        public int? SubgroupNumber { get; set; }
    }
}
