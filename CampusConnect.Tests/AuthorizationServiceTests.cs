using CampusConnect.Models;
using CampusConnect.Services;
using CampusConnect.Utilities;
using Xunit;

namespace CampusConnect.Tests;

public sealed class AuthorizationServiceTests
{
    [Fact]
    public void RequireAuthenticated_NullSession_ThrowsAuthorizationException()
    {
        AuthorizationService service = new AuthorizationService();

        Assert.Throws<AuthorizationException>(
            () => service.RequireAuthenticated(null));
    }

    [Fact]
    public void RequireAuthenticated_ValidSession_DoesNotThrow()
    {
        AuthorizationService service = new AuthorizationService();
        LoginSession session = CreateSession(Role.Admin);

        service.RequireAuthenticated(session);
    }

    [Theory]
    [InlineData(Role.Admin)]
    [InlineData(Role.Faculty)]
    [InlineData(Role.Student)]
    public void RequireRole_MatchingRole_Allows(Role role)
    {
        AuthorizationService service = new AuthorizationService();
        LoginSession session = CreateSession(role);

        service.RequireRole(session, role);
    }

    [Theory]
    [InlineData(Role.Student, Role.Admin)]
    [InlineData(Role.Faculty, Role.Admin)]
    [InlineData(Role.Admin, Role.Student)]
    public void RequireRole_DifferentRole_ThrowsAuthorizationException(
        Role sessionRole,
        Role requiredRole)
    {
        AuthorizationService service = new AuthorizationService();
        LoginSession session = CreateSession(sessionRole);

        Assert.Throws<AuthorizationException>(
            () => service.RequireRole(session, requiredRole));
    }

    [Fact]
    public void RequireAnyRole_ListedRole_Allows()
    {
        AuthorizationService service = new AuthorizationService();
        LoginSession session = CreateSession(Role.Faculty);

        service.RequireAnyRole(session, Role.Admin, Role.Faculty);
    }

    [Fact]
    public void RequireAnyRole_UnlistedRole_ThrowsAuthorizationException()
    {
        AuthorizationService service = new AuthorizationService();
        LoginSession session = CreateSession(Role.Student);

        Assert.Throws<AuthorizationException>(
            () => service.RequireAnyRole(session, Role.Admin, Role.Faculty));
    }

    [Fact]
    public void RequireAnyRole_NullSession_ThrowsAuthorizationException()
    {
        AuthorizationService service = new AuthorizationService();

        Assert.Throws<AuthorizationException>(
            () => service.RequireAnyRole(null, Role.Admin));
    }

    [Fact]
    public void RequireAnyRole_EmptyRoleList_ThrowsArgumentException()
    {
        AuthorizationService service = new AuthorizationService();
        LoginSession session = CreateSession(Role.Admin);

        Assert.Throws<ArgumentException>(
            () => service.RequireAnyRole(session));
    }

    [Fact]
    public void RequireAnyRole_NullRoleArray_ThrowsArgumentNullException()
    {
        AuthorizationService service = new AuthorizationService();
        LoginSession session = CreateSession(Role.Admin);

        Assert.Throws<ArgumentNullException>(
            () => service.RequireAnyRole(session, null!));
    }

    private static LoginSession CreateSession(Role role)
    {
        return new LoginSession("USR-0001", "user1", role, "Test User");
    }
}
