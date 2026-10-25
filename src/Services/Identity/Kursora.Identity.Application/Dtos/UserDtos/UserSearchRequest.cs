using Kursora.Core.Requests;

namespace Kursora.Identity.Application.Dtos.UserDtos;

public class UserSearchRequest : PaginationRequestDto
{
    public string? Search { get; set; }
    public string? Role { get; set; }
}
