using Kursora.Identity.Domain.Enums;

namespace Kursora.Identity.Application.Dtos.AuthDtos;

public class RegisterRequest
{
    public string Email { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public RegisterableRole Role { get; set; }
}
