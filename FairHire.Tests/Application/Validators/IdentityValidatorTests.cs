using FairHire.Application.Common;
using FairHire.Application.DTOs.Authentication;
using FairHire.Application.DTOs.Users;
using FairHire.Application.Validators.Authentication;
using FairHire.Application.Validators.Users;

namespace FairHire.Tests.Application.Validators;

public sealed class IdentityValidatorTests
{
    [Theory]
    [InlineData("user@example.com", "CorrectHorse!123", true)]
    [InlineData("not-an-email", "CorrectHorse!123", false)]
    [InlineData("", "CorrectHorse!123", false)]
    [InlineData("user@example.com", "", false)]
    public void LoginRequestValidator_ValidatesEmailAndPassword(
        string email,
        string password,
        bool expected)
    {
        var result = new LoginRequestValidator().Validate(new LoginRequest(email, password));

        Assert.Equal(expected, result.IsValid);
    }

    [Fact]
    public void LoginRequestValidator_WithOverlongValues_IsInvalid()
    {
        var result = new LoginRequestValidator().Validate(new LoginRequest(
            $"{new string('a', 250)}@example.com",
            new string('a', 257)));

        Assert.False(result.IsValid);
    }

    [Fact]
    public void ChangePasswordRequestValidator_WithSamePassword_IsInvalid()
    {
        var result = new ChangePasswordRequestValidator().Validate(new ChangePasswordRequest(
            Guid.NewGuid(),
            "CurrentPassword!123",
            "CurrentPassword!123"));

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, failure => failure.PropertyName == "NewPassword");
    }

    [Fact]
    public void ChangePasswordRequestValidator_WithShortNewPassword_IsInvalid()
    {
        var result = new ChangePasswordRequestValidator().Validate(new ChangePasswordRequest(
            Guid.NewGuid(),
            "CurrentPassword!123",
            "Short!1"));

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, failure => failure.PropertyName == "NewPassword");
    }

    [Theory]
    [InlineData("", false)]
    [InlineData("token", true)]
    public void RefreshTokenRequestValidator_RequiresToken(string token, bool expected)
    {
        var result = new RefreshTokenRequestValidator().Validate(new RefreshTokenRequest(token));

        Assert.Equal(expected, result.IsValid);
    }

    [Fact]
    public void RefreshTokenRequestValidator_WithOverlongToken_IsInvalid()
    {
        var result = new RefreshTokenRequestValidator().Validate(new RefreshTokenRequest(
            new string('a', 513)));

        Assert.False(result.IsValid);
    }

    [Fact]
    public void LogoutRequestValidator_RequiresToken()
    {
        var result = new LogoutRequestValidator().Validate(new LogoutRequest(string.Empty));

        Assert.False(result.IsValid);
    }

    [Fact]
    public void CreateUserRequestValidator_WithValidRequest_IsValid()
    {
        var result = new CreateUserRequestValidator().Validate(ValidCreateRequest());

        Assert.True(result.IsValid);
    }

    [Fact]
    public void CreateUserRequestValidator_WithInvalidEmail_IsInvalid()
    {
        var request = ValidCreateRequest() with { Email = "not-an-email" };

        var result = new CreateUserRequestValidator().Validate(request);

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, failure => failure.PropertyName == "Email");
    }

    [Fact]
    public void CreateUserRequestValidator_WithShortPassword_IsInvalid()
    {
        var request = ValidCreateRequest() with { Password = "Short!1" };

        var result = new CreateUserRequestValidator().Validate(request);

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, failure => failure.PropertyName == "Password");
    }

    [Fact]
    public void CreateUserRequestValidator_WithUnknownRole_IsInvalid()
    {
        var request = ValidCreateRequest() with { Roles = ["SuperUser"] };

        var result = new CreateUserRequestValidator().Validate(request);

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, failure => failure.PropertyName == "Roles[0]");
    }

    [Fact]
    public void CreateUserRequestValidator_WithDuplicateRoles_IsInvalid()
    {
        var request = ValidCreateRequest() with
        {
            Roles = [AppRoles.Auditor, AppRoles.Auditor]
        };

        var result = new CreateUserRequestValidator().Validate(request);

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, failure => failure.PropertyName == "Roles");
    }

    [Fact]
    public void UpdateUserRequestValidator_RequiresDisplayName()
    {
        var result = new UpdateUserRequestValidator().Validate(new UpdateUserRequest(
            Guid.NewGuid(),
            Guid.NewGuid(),
            string.Empty));

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, failure => failure.PropertyName == "DisplayName");
    }

    [Fact]
    public void UpdateUserRolesRequestValidator_RequiresAtLeastOneKnownRole()
    {
        var validator = new UpdateUserRolesRequestValidator();

        var empty = validator.Validate(new UpdateUserRolesRequest(
            Guid.NewGuid(),
            Guid.NewGuid(),
            []));
        var unknown = validator.Validate(new UpdateUserRolesRequest(
            Guid.NewGuid(),
            Guid.NewGuid(),
            ["Root"]));

        Assert.False(empty.IsValid);
        Assert.False(unknown.IsValid);
    }

    [Fact]
    public void SetUserStatusRequestValidator_RequiresIdentifiers()
    {
        var result = new SetUserStatusRequestValidator().Validate(new SetUserStatusRequest(
            Guid.Empty,
            Guid.Empty,
            false));

        Assert.False(result.IsValid);
    }

    [Fact]
    public void ResetUserPasswordRequestValidator_RequiresStrongPassword()
    {
        var result = new ResetUserPasswordRequestValidator().Validate(new ResetUserPasswordRequest(
            Guid.NewGuid(),
            Guid.NewGuid(),
            "short"));

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, failure => failure.PropertyName == "NewPassword");
    }

    [Theory]
    [InlineData(1, 20, true)]
    [InlineData(0, 20, false)]
    [InlineData(1, 0, false)]
    [InlineData(1, 101, false)]
    public void UserQueryValidator_ValidatesPagination(int page, int pageSize, bool expected)
    {
        var result = new UserQueryValidator().Validate(new UserQuery(page, pageSize));

        Assert.Equal(expected, result.IsValid);
    }

    [Fact]
    public void UserQueryValidator_WithUnknownRole_IsInvalid()
    {
        var result = new UserQueryValidator().Validate(new UserQuery(
            1,
            20,
            Role: "UnknownRole"));

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, failure => failure.PropertyName == "Role");
    }

    [Fact]
    public void UserQueryValidator_WithValidRole_IsValid()
    {
        var result = new UserQueryValidator().Validate(new UserQuery(
            2,
            50,
            "test",
            true,
            AppRoles.Admin));

        Assert.True(result.IsValid);
    }

    private static CreateUserRequest ValidCreateRequest()
    {
        return new CreateUserRequest(
            Guid.NewGuid(),
            "new@fairhire.test",
            "New User",
            "InitialPass!123",
            [AppRoles.Auditor]);
    }
}
