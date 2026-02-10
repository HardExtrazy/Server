namespace School.API.Models.DTOs
{
    public class RegisterResponseDto
    {
        public bool Success { get; set; }
        public string? Message { get; set; }
        public UserInfoDto? User { get; set; }
        public List<string>? Errors { get; set; }
    }
}