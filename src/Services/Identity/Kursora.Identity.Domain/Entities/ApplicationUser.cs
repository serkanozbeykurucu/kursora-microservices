using Kursora.Identity.Domain.Abstract;
using Microsoft.AspNetCore.Identity;

namespace Kursora.Identity.Domain.Entities;

public class ApplicationUser : IdentityUser<Guid>, IEntity
{
    public string FullName { get; set; } = string.Empty;
    public bool IsDeleted { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public string? CreatedBy { get; set; }
    public string? UpdatedBy { get; set; }
}
