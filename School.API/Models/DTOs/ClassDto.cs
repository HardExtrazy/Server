namespace School.API.Models.DTOs
{
    public class ClassDto
    {      
        public string FullClassName { get; set; } = string.Empty;
        public string Mentor { get; set; } = string.Empty;
        public int WorkLoad { get; set; }
        public int Shift { get; set; }
    }
}
