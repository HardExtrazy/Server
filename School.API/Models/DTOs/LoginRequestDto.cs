using System.ComponentModel.DataAnnotations;

namespace School.API.Models.DTOs
{
    public class LoginRequestDto
    {
        [Required(ErrorMessage = "Логин обязателен")]
        [MaxLength(50, ErrorMessage = "Логин не должен превышать 50 символов")]
        [MinLength(5, ErrorMessage = "Логин должен быть не менее 5 символов")]
        public string Login { get; set; } = string.Empty;

        [Required(ErrorMessage = "Пароль обязателен")]
        [MinLength(6, ErrorMessage = "Пароль должен быть не менее 6 символов")]
        public string Password { get; set; } = string.Empty;
    }
}
