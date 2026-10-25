namespace Kursora.Identity.Application.Dtos.UserDtos;

public class UpdateUserRequest
{
    public string FullName { get; set; } = string.Empty;
    public string Role { get; set; } = string.Empty;
}
