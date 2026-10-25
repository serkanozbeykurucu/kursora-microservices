namespace Kursora.Identity.Infrastructure.Persistence.Seed;

public static class IdentitySeedConstants
{
    public static readonly Guid StudentRoleId = Guid.Parse("aaaaaaaa-aaaa-7aaa-8aaa-aaaaaaaaaaa1");
    public static readonly Guid InstructorRoleId = Guid.Parse("aaaaaaaa-aaaa-7aaa-8aaa-aaaaaaaaaaa2");
    public static readonly Guid AdminRoleId = Guid.Parse("aaaaaaaa-aaaa-7aaa-8aaa-aaaaaaaaaaa3");

    public static readonly Guid AdminUserId = Guid.Parse("11111111-1111-7111-8111-111111111111");
    public static readonly Guid AyseInstructorId = Guid.Parse("22222222-2222-7222-8222-222222222222");
    public static readonly Guid JohnInstructorId = Guid.Parse("33333333-3333-7333-8333-333333333333");
    public static readonly Guid Student1UserId = Guid.Parse("44444444-4444-7444-8444-444444444441");
    public static readonly Guid Student2UserId = Guid.Parse("44444444-4444-7444-8444-444444444442");
    public static readonly Guid Student3UserId = Guid.Parse("44444444-4444-7444-8444-444444444443");

    public const string SeedPassword = "Passw0rd!";
}
