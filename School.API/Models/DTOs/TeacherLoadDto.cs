namespace School.API.Models.DTOs
{
    public class TeacherLoadDto
    {
        public string ClassName { get; set; } = string.Empty;
        public string TeacherName { get; set; } = string.Empty;
        public string SubjectName { get; set; } = string.Empty;
        public string Subgroup { get; set; } = string.Empty;
        public int WeeklyHours { get; set; }
    }
}
