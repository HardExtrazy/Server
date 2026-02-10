using System.ComponentModel.DataAnnotations;

namespace School.API.Models.DTOs
{
    public class RegisterRequestDto
    {
        [Required(ErrorMessage = "Логин обязателен")]
        [MaxLength(50, ErrorMessage = "Логин не должен превышать 50 символов")]
        [MinLength(5, ErrorMessage = "Логин должен быть не менее 5 символов")]
        [RegularExpression(@"^[a-zA-Z0-9_]+$", ErrorMessage = "Логин может содержать только буквы, цифры и нижнее подчеркивание")]
        public string Login { get; set; } = string.Empty;

        [Required(ErrorMessage = "Email обязателен")]
        [EmailAddress(ErrorMessage = "Некорректный формат email")]
        [MaxLength(255, ErrorMessage = "Email не должен превышать 255 символов")]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "Пароль обязателен")]
        [MinLength(6, ErrorMessage = "Пароль должен быть не менее 6 символов")]
        [MaxLength(100, ErrorMessage = "Пароль не должен превышать 100 символов")]
        public string Password { get; set; } = string.Empty;

        [Required(ErrorMessage = "Подтверждение пароля обязательно")]
        [Compare("Password", ErrorMessage = "Пароли не совпадают")]
        public string ConfirmPassword { get; set; } = string.Empty;

        [Required(ErrorMessage = "Имя обязательно")]
        [MaxLength(50, ErrorMessage = "Имя не должно превышать 50 символов")]
        public string FirstName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Фамилия обязательна")]
        [MaxLength(50, ErrorMessage = "Фамилия не должна превышать 50 символов")]
        public string LastName { get; set; } = string.Empty;

        [MaxLength(50, ErrorMessage = "Отчество не должно превышать 50 символов")]
        public string? Surename { get; set; }

        [Phone(ErrorMessage = "Некорректный формат телефона")]
        [MaxLength(20, ErrorMessage = "Телефон не должен превышать 20 символов")]
        public string? PhoneNumber { get; set; }

        [Required(ErrorMessage = "Дата рождения обязательна")]
        public DateOnly DateOfBirth { get; set; }

        [Required(ErrorMessage = "Образование обязательно")]
        [Range(1, int.MaxValue, ErrorMessage = "Выберите образование")]
        public int EducationId { get; set; }

        [Required(ErrorMessage = "Должность обязательна")]
        [Range(1, int.MaxValue, ErrorMessage = "Выберите должность")]
        public int RoleId { get; set; }
    }
}
