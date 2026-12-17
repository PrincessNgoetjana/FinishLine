using System.Net;
using System.Net.Http.Json;
using FinishLine.API.Dtos;
using FinishLine.API.Models;
using FinishLine.API.Services;
using Xunit;

namespace FinishLine.API.Tests;

/// <summary>User registration, login, logout and session tests.</summary>
public class AuthTests : ApiTestBase
{
    [Fact]
    public async Task Register_AsParticipant_Returns201_AndStoresHashedPassword()
    {
        var response = await Client.PostAsJsonAsync("/api/auth/register", new
        {
            name = "Test Runner", email = "runner@test.com", password = "SecurePass1!",
            role = "Participant", dateOfBirth = "2001-02-03"
        });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var body = await ReadAsync<AuthResponse>(response);
        Assert.Equal(UserRole.Participant, body.Role);

        var saved = UseDb(db => db.Participants.Single(p => p.Email == "runner@test.com"));
        Assert.NotEqual("SecurePass1!", saved.PasswordHash);                 // not stored in plain text
        Assert.True(PasswordHelper.Verify(saved.PasswordHash, "SecurePass1!")); // but the hash matches
    }

    [Fact]
    public async Task Register_AsOrganiser_Returns201_AndSavesInOrganisersTable()
    {
        var response = await Client.PostAsJsonAsync("/api/auth/register", new
        {
            name = "Test Organiser", email = "organiser@test.com", password = "SecurePass1!",
            role = "Organiser", phone = "0123456789"
        });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.True(UseDb(db => db.Organisers.Any(o => o.Email == "organiser@test.com")));
        Assert.False(UseDb(db => db.Participants.Any(p => p.Email == "organiser@test.com")));
    }

    [Fact]
    public async Task Register_WithFutureDateOfBirth_Returns400_AndSavesNothing()
    {
        var response = await Client.PostAsJsonAsync("/api/auth/register", new
        {
            name = "Future Runner", email = "future@test.com", password = "SecurePass1!",
            role = "Participant", dateOfBirth = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(2)).ToString("yyyy-MM-dd")
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.False(UseDb(db => db.Participants.Any(p => p.Email == "future@test.com")));
    }

    [Fact]
    public async Task Register_WithEmailAlreadyUsedByAnotherRole_Returns409()
    {
        var response = await Client.PostAsJsonAsync("/api/auth/register", new
        {
            name = "Duplicate", email = Sipho, password = "SecurePass1!", role = "Organiser"
        });

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task Register_WithoutRole_Returns400()
    {
        var response = await Client.PostAsJsonAsync("/api/auth/register", new
        {
            name = "No Role", email = "norole@test.com", password = "SecurePass1!"
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Register_WithShortPassword_Returns400()
    {
        var response = await Client.PostAsJsonAsync("/api/auth/register", new
        {
            name = "Short", email = "short@test.com", password = "123", role = "Participant"
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Login_WithValidCredentials_Returns200_AndRole()
    {
        var response = await Client.PostAsJsonAsync("/api/auth/login", new { email = Thabo, password = SeedPassword });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await ReadAsync<AuthResponse>(response);
        Assert.Equal(UserRole.Organiser, body.Role);
        Assert.Equal(1, body.UserId);
    }

    [Fact]
    public async Task Login_AfterRegistering_Returns200()
    {
        await Client.PostAsJsonAsync("/api/auth/register", new
        {
            name = "New User", email = "new@test.com", password = "SecurePass1!", role = "Participant"
        });

        var response = await Client.PostAsJsonAsync("/api/auth/login", new { email = "new@test.com", password = "SecurePass1!" });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Login_WithWrongPassword_Returns401()
    {
        var response = await Client.PostAsJsonAsync("/api/auth/login", new { email = Thabo, password = "WrongPassword!" });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Login_WithUnknownEmail_Returns401()
    {
        var response = await Client.PostAsJsonAsync("/api/auth/login", new { email = "nobody@test.com", password = SeedPassword });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Profile_WithoutLogin_Returns401()
    {
        var response = await Client.GetAsync("/api/users/me");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Profile_AfterLogin_Returns200_WithOwnDetails()
    {
        await LoginAsync(Sipho);

        var response = await Client.GetAsync("/api/users/me");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var profile = await ReadAsync<ProfileResponse>(response);
        Assert.Equal(Sipho, profile.Email);
        Assert.Equal(UserRole.Participant, profile.Role);
    }

    [Fact]
    public async Task Logout_EndsSession_SoProtectedEndpointsReturn401()
    {
        await LoginAsync(Sipho);

        var logout = await Client.PostAsync("/api/auth/logout", null);
        var afterLogout = await Client.GetAsync("/api/users/me");

        Assert.Equal(HttpStatusCode.NoContent, logout.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, afterLogout.StatusCode);
    }
}
