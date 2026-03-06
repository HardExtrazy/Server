namespace School.API.Models.DTOs
{
    public class SubjectDistributionDto
    {
        public bool Success { get; set; }
        public string Message { get; set; } = string.Empty;
        public List<AssignedLessonDto> AssignedLessons { get; set; } = new List<AssignedLessonDto>();
        public List<TeacherLoadResultDto> TeacherLoads { get; set; } = new List<TeacherLoadResultDto>();
        public List<string> Warnings { get; set; } = new List<string>();
        public List<string> DetailedLog { get; set; } = new List<string>();
    }
}
