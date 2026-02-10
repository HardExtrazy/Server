namespace School.API.Models.DTOs
{
    public class ReferenceItemDto
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
    }

    public class ReferenceDataDto
    {
        public List<ReferenceItemDto> Educations { get; set; } = new();
        public List<ReferenceItemDto> Roles { get; set; } = new();
    }
}