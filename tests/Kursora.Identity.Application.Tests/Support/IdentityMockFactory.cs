using Kursora.Core.Responses;
using Kursora.Identity.Application.Interfaces.Repositories;
using Kursora.Identity.Domain.Entities;
using Microsoft.AspNetCore.Identity;
using Moq;

namespace Kursora.Identity.Application.Tests.Support;

public static class IdentityMockFactory
{
    public static Mock<UserManager<ApplicationUser>> CreateUserManager()
    {
        var userStore = new Mock<IUserStore<ApplicationUser>>();

        return new Mock<UserManager<ApplicationUser>>(
            userStore.Object, null!, null!, null!, null!, null!, null!, null!, null!);
    }

    public static Mock<RoleManager<IdentityRole<Guid>>> CreateRoleManager()
    {
        var roleStore = new Mock<IRoleStore<IdentityRole<Guid>>>();

        return new Mock<RoleManager<IdentityRole<Guid>>>(
            roleStore.Object, null!, null!, null!, null!);
    }

    public static Mock<IUnitOfWork> CreateUnitOfWorkThatRunsOperations()
    {
        var unitOfWork = new Mock<IUnitOfWork>();

        unitOfWork
            .Setup(transaction => transaction.ExecuteInTransactionAsync(It.IsAny<Func<CancellationToken, Task<IServiceResponse>>>(), It.IsAny<CancellationToken>()))
            .Returns((Func<CancellationToken, Task<IServiceResponse>> operation, CancellationToken cancellationToken) => operation(cancellationToken));

        unitOfWork
            .Setup(transaction => transaction.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        return unitOfWork;
    }

    public static IdentityResult FailedResult(string description)
    {
        return IdentityResult.Failed(new IdentityError { Code = "Test", Description = description });
    }
}
