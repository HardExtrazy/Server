namespace School.API.Models.DTOs
{
    public class TeacherDto
    {
        public int Id { get; set; }
        public string FirstName { get; set; } = string.Empty;
        public string LastName { get; set; } = string.Empty;
        public string? Surename { get; set; }
        public string Subjects { get; set; } = string.Empty; 
    }
}