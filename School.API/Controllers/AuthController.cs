using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using School.API.Data;
using School.API.Models.DTOs;
using School.API.Services;
using System.Security.Claims;
using Microsoft.EntityFrameworkCore;

namespace School.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Produces("application/json")]
    public class AuthController : ControllerBase
    {
        private readonly IAuthService _authService;
        private readonly SchoolDbContext _context;

        public AuthController(SchoolDbContext context, IAuthService authService)
        {

            _authService = authService;
            _context = context;
        }

        /// <summary>
        /// Вход в систему
        /// </summary>
        [HttpPost("login")]
        [ProducesResponseType(typeof(LoginResponseDto), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(LoginResponseDto), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> Login([FromBody] LoginRequestDto loginRequest)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(new LoginResponseDto
                {
                    Success = false,
                    Message = "Некорректные данные запроса"
                });
            }

            var result = await _authService.LoginAsync(loginRequest);

            if (!result.Success)
            {
                return Unauthorized(result);
            }

            return Ok(result);
        }

        /// <summary>
        /// Регистрация нового пользователя
        /// </summary>
        [HttpPost("register")]
        [ProducesResponseType(typeof(RegisterResponseDto), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(RegisterResponseDto), StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> Register([FromBody] RegisterRequestDto registerRequest)
        {
            if (!ModelState.IsValid)
            {
                var errors = ModelState.Values
                    .SelectMany(v => v.Errors)
                    .Select(e => e.ErrorMessage)
                    .ToList();

                return BadRequest(new RegisterResponseDto
                {
                    Success = false,
                    Message = "Некорректные данные запроса",
                    Errors = errors
                });
            }

            var result = await _authService.RegisterAsync(registerRequest);

            if (!result.Success)
            {
                return BadRequest(result);
            }

            return Ok(result);
        }

        /// <summary>
        /// Проверка доступности логина
        /// </summary>
        [HttpGet("check-login/{login}")]
        [AllowAnonymous]
        [ProducesResponseType(typeof(object), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> CheckLogin(string login)
        {
            if (string.IsNullOrWhiteSpace(login))
            {
                return BadRequest(new { available = false, message = "Логин не может быть пустым" });
            }

            var exists = await _authService.IsLoginExistsAsync(login);

            return Ok(new
            {
                available = !exists,
                message = exists ? "Логин уже занят" : "Логин свободен"
            });
        }

        /// <summary>
        /// Проверка доступности email
        /// </summary>
        [HttpGet("check-email/{email}")]
        [AllowAnonymous]
        [ProducesResponseType(typeof(object), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> CheckEmail(string email)
        {
            if (string.IsNullOrWhiteSpace(email))
            {
                return BadRequest(new { available = false, message = "Email не может быть пустым" });
            }

            var exists = await _authService.IsEmailExistsAsync(email);

            return Ok(new
            {
                available = !exists,
                message = exists ? "Email уже используется" : "Email свободен"
            });
        }

        /// <summary>
        /// Проверка доступности сервера
        /// </summary>
        [HttpGet("health")]
        [ProducesResponseType(typeof(object), StatusCodes.Status200OK)]
        public IActionResult HealthCheck()
        {
            return Ok(new
            {
                Status = "OK",
                Message = "Сервер работает",
                Timestamp = DateTime.UtcNow
            });
        }
        [HttpGet("current-user")]
        [Authorize]
        [ProducesResponseType(typeof(UserDto), StatusCodes.Status200OK)]
        public async Task<IActionResult> GetCurrentUser()
        {
            try
            {
                // Получаем ID из JWT токена
                var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

                if (string.IsNullOrEmpty(userIdClaim) || !int.TryParse(userIdClaim, out int userId))
                {
                    return Unauthorized(new { message = "Не удалось определить пользователя" });
                }

                // Находим пользователя в БД
                var user = await _context.Users
                    .Include(u => u.Role)
                    .FirstOrDefaultAsync(u => u.Id == userId);

                if (user == null)
                {
                    return NotFound(new { message = "Пользователь не найден" });
                }

                // Возвращаем DTO
                var userDto = new UserDto
                {
                    Id = user.Id,
                    FirstName = user.FirstName,
                    LastName = user.LastName,
                    Surename = user.Surename,
                    DateOfBirth = user.DateOfBirth,
                    Email = user.Email ?? string.Empty,
                    PhoneNumber = user.PhoneNumber,
                    RoleId = user.RoleId
                };

                return Ok(userDto);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "Ошибка сервера", error = ex.Message });
            }
        }
    }
}