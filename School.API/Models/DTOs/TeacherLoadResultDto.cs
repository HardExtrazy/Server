namespace School.API.Models.DTOs
{
    public class TeacherLoadResultDto
    {
        public int TeacherId { get; set; }
        public string TeacherName { get; set; }
        public bool IsClassTeacher { get; set; }
        public int CurrentLoad { get; set; }
        public int MaxLoad { get; set; }
        public List<SubjectInfoDto> Subjects { get; set; } = new List<SubjectInfoDto>();
    }
}
