using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using School.API.Data;
using School.API.Models.DTOs;
using School.API.Models.Entities;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;

namespace School.API.Services
{
    public class AuthService : IAuthService
    {
        private readonly SchoolDbContext _context;
        private readonly IConfiguration _configuration;

        public AuthService(SchoolDbContext context, IConfiguration configuration)
        {
            _context = context;
            _configuration = configuration;
        }

        public async Task<LoginResponseDto> LoginAsync(LoginRequestDto loginRequest)
        {
            try
            {
                // 1. Находим пользователя по логину
                var user = await _context.Users
                    .Include(u => u.Role)
                    .FirstOrDefaultAsync(u => u.Login == loginRequest.Login);

                // 2. Проверяем существование пользователя
                if (user == null)
                {
                    return new LoginResponseDto
                    {
                        Success = false,
                        Message = "Пользователь с таким логином не найден"
                    };
                }

                // 3. Проверяем, что у пользователя есть пароль
                if (string.IsNullOrEmpty(user.HashPassword))
                {
                    return new LoginResponseDto
                    {
                        Success = false,
                        Message = "У данного пользователя нет доступа к системе"
                    };
                }

                // 4. Проверяем пароль
                if (!BCrypt.Net.BCrypt.Verify(loginRequest.Password, user.HashPassword))
                {
                    return new LoginResponseDto
                    {
                        Success = false,
                        Message = "Неверный пароль"
                    };
                }

                // 5. Генерируем JWT токен
                var token = GenerateJwtToken(user);

                // 6. Возвращаем успешный ответ
                return new LoginResponseDto
                {
                    Success = true,
                    Token = token,
                    Message = "Вход выполнен успешно",
                    User = new UserInfoDto
                    {
                        Id = user.Id,
                        Login = user.Login!,
                        FullName = user.FullName,
                        Email = user.Email,
                        Role = user.Role?.Name
                    }
                };
            }
            catch (Exception ex)
            {
                // Логируем ошибку
                Console.WriteLine($"Ошибка при входе: {ex.Message}");

                return new LoginResponseDto
                {
                    Success = false,
                    Message = "Произошла внутренняя ошибка сервера"
                };
            }
        }

        public async Task<RegisterResponseDto> RegisterAsync(RegisterRequestDto registerRequest)
        {
            var errors = new List<string>();

            try
            {
                // 1. Проверка уникальности логина
                if (await IsLoginExistsAsync(registerRequest.Login))
                {
                    errors.Add("Пользователь с таким логином уже существует");
                }

                // 2. Проверка уникальности email
                if (await IsEmailExistsAsync(registerRequest.Email))
                {
                    errors.Add("Пользователь с таким email уже существует");
                }

                // 3. Проверка возраста (минимальный возраст 18 лет)
                var minDate = DateOnly.FromDateTime(DateTime.Today.AddYears(-18));
                if (registerRequest.DateOfBirth > minDate)
                {
                    errors.Add("Возраст должен быть не менее 18 лет");
                }

                // 4. Проверка существования образования
                var educationExists = await _context.Educations
                    .AnyAsync(e => e.Id == registerRequest.EducationId);
                if (!educationExists)
                {
                    errors.Add("Указанное образование не найдено");
                }

                // 5. Проверка существования роли
                var roleExists = await _context.Roles
                    .AnyAsync(r => r.Id == registerRequest.RoleId);
                if (!roleExists)
                {
                    errors.Add("Указанная должность не найдена");
                }

                // Если есть ошибки валидации
                if (errors.Any())
                {
                    return new RegisterResponseDto
                    {
                        Success = false,
                        Message = "Ошибка валидации данных",
                        Errors = errors
                    };
                }

                // 6. Создание нового пользователя
                var user = new User
                {
                    Login = registerRequest.Login,
                    HashPassword = BCrypt.Net.BCrypt.HashPassword(registerRequest.Password),
                    Email = registerRequest.Email,
                    FirstName = registerRequest.FirstName,
                    LastName = registerRequest.LastName,
                    Surename = registerRequest.Surename,
                    PhoneNumber = registerRequest.PhoneNumber,
                    DateOfBirth = registerRequest.DateOfBirth,
                    EducationId = registerRequest.EducationId,
                    RoleId = registerRequest.RoleId
                };

                // 7. Сохранение в БД
                _context.Users.Add(user);
                await _context.SaveChangesAsync();

                // 8. Получение полных данных пользователя
                var createdUser = await _context.Users
                    .Include(u => u.Role)
                    .Include(u => u.Education)
                    .FirstOrDefaultAsync(u => u.Id == user.Id);

                return new RegisterResponseDto
                {
                    Success = true,
                    Message = "Регистрация прошла успешно",
                    User = new UserInfoDto
                    {
                        Id = createdUser!.Id,
                        Login = createdUser.Login!,
                        FullName = createdUser.FullName,
                        Email = createdUser.Email,
                        Role = createdUser.Role?.Name
                    }
                };
            }
            catch (DbUpdateException ex)
            {
                // Обработка ошибок БД
                Console.WriteLine($"Ошибка БД при регистрации: {ex.Message}");
                errors.Add("Ошибка при сохранении данных в базу");

                return new RegisterResponseDto
                {
                    Success = false,
                    Message = "Ошибка базы данных",
                    Errors = errors
                };
            }
            catch (Exception ex)
            {
                // Общая обработка ошибок
                Console.WriteLine($"Ошибка при регистрации: {ex.Message}");
                errors.Add("Внутренняя ошибка сервера");

                return new RegisterResponseDto
                {
                    Success = false,
                    Message = "Внутренняя ошибка сервера",
                    Errors = errors
                };
            }
        }

        public async Task<bool> ValidateUserAsync(string login, string password)
        {
            var user = await _context.Users
                .FirstOrDefaultAsync(u => u.Login == login);

            if (user == null || string.IsNullOrEmpty(user.HashPassword))
                return false;

            return BCrypt.Net.BCrypt.Verify(password, user.HashPassword);
        }

        public async Task<bool> IsLoginExistsAsync(string login)
        {
            return await _context.Users
                .AnyAsync(u => u.Login == login);
        }

        public async Task<bool> IsEmailExistsAsync(string email)
        {
            return await _context.Users
                .AnyAsync(u => u.Email == email);
        }

        private string GenerateJwtToken(User user)
        {
            var jwtSettings = _configuration.GetSection("JwtSettings");
            var secretKey = Encoding.UTF8.GetBytes(jwtSettings["SecretKey"]!);
            var issuer = jwtSettings["Issuer"] ?? "School.API";
            var audience = jwtSettings["Audience"] ?? "School.Client";
            var expiryMinutes = int.TryParse(jwtSettings["ExpiryMinutes"], out var minutes) ? minutes : 60;

            var claims = new[]
            {
                new Claim(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
                new Claim(JwtRegisteredClaimNames.UniqueName, user.Login!),
                new Claim(ClaimTypes.Name, user.FullName),
                new Claim(ClaimTypes.Email, user.Email ?? ""),
                new Claim(ClaimTypes.Role, user.Role?.Name ?? "User"),
                new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
            };

            var tokenDescriptor = new SecurityTokenDescriptor
            {
                Subject = new ClaimsIdentity(claims),
                Expires = DateTime.UtcNow.AddMinutes(expiryMinutes),
                Issuer = issuer,
                Audience = audience,
                SigningCredentials = new SigningCredentials(
                    new SymmetricSecurityKey(secretKey),
                    SecurityAlgorithms.HmacSha256Signature)
            };

            var tokenHandler = new JwtSecurityTokenHandler();
            var token = tokenHandler.CreateToken(tokenDescriptor);

            return tokenHandler.WriteToken(token);
        }
    }
}