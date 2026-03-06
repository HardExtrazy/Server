namespace School.API.Models.DTOs
{
    public class StudyLoadDto
    {
        public int SubjectId { get; set; }
        public string SubjectName { get; set; } = string.Empty;
        public int ClassNumber { get; set; }
        public int Hours { get; set; }
    }
}
