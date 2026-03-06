namespace School.API.Models.DTOs
{
    public class LessonGenerationDto
    {
        public bool Success { get; set; }
        public string Message { get; set; } = string.Empty;
        public int LessonsCreated { get; set; }
        public int LessonsDeleted { get; set; }
        public List<GeneratedLessonInfoDto> CreatedLessons { get; set; } = new List<GeneratedLessonInfoDto>();
        public List<string> Warnings { get; set; } = new List<string>();
        public List<string> Errors { get; set; } = new List<string>();
    }
}
