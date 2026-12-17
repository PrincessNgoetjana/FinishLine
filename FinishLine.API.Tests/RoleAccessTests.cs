using System.Net;
using Xunit;

namespace FinishLine.API.Tests;

/// <summary>
/// Role-based access tests: Participants cannot use Organiser functionality and vice versa,
/// anonymous users cannot reach protected endpoints, and public endpoints stay open.
/// </summary>
public class RoleAccessTests : ApiTestBase
{
    [Theory]
    [InlineData("POST", "/api/events")]
    [InlineData("PUT", "/api/events/1")]
    [InlineData("DELETE", "/api/events/1")]
    [InlineData("GET", "/api/events/mine")]
    [InlineData("POST", "/api/events/1/categories")]
    [InlineData("PUT", "/api/events/1/categories/1")]
    [InlineData("DELETE", "/api/events/1/categories/1")]
    [InlineData("GET", "/api/events/1/enrolments")]
    [InlineData("POST", "/api/events/1/categories/1/results")]
    [InlineData("PUT", "/api/results/1")]
    public async Task Participant_IsRejected_FromOrganiserEndpoints(string method, string url)
    {
        await LoginAsync(Sipho);

        var response = await SendAsync(method, url, new { });

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Theory]
    [InlineData("POST", "/api/events/2/categories/4/enrolments")]
    [InlineData("GET", "/api/enrolments/me")]
    [InlineData("DELETE", "/api/enrolments/1")]
    [InlineData("GET", "/api/results/me")]
    public async Task Organiser_IsRejected_FromParticipantEndpoints(string method, string url)
    {
        await LoginAsync(Thabo);

        var response = await SendAsync(method, url, new { });

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Theory]
    [InlineData("GET", "/api/users/me")]
    [InlineData("PUT", "/api/users/me")]
    [InlineData("POST", "/api/auth/logout")]
    [InlineData("POST", "/api/events")]
    [InlineData("PUT", "/api/events/1")]
    [InlineData("DELETE", "/api/events/1")]
    [InlineData("POST", "/api/events/1/categories")]
    [InlineData("POST", "/api/events/2/categories/4/enrolments")]
    [InlineData("GET", "/api/enrolments/me")]
    [InlineData("GET", "/api/events/1/enrolments")]
    [InlineData("POST", "/api/events/1/categories/1/results")]
    [InlineData("GET", "/api/results/me")]
    public async Task Anonymous_IsRejected_FromProtectedEndpoints(string method, string url)
    {
        var response = await SendAsync(method, url, new { });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Theory]
    [InlineData("/api/events")]
    [InlineData("/api/events/1")]
    [InlineData("/api/events/1/categories")]
    [InlineData("/api/events/1/categories/1")]
    [InlineData("/api/events/1/categories/1/results")]
    public async Task PublicEndpoints_AreOpen_WithoutLogin(string url)
    {
        var response = await Client.GetAsync(url);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Participant_CannotCreateEvent_AndNothingIsSaved()
    {
        await LoginAsync(Amahle);
        int before = UseDb(db => db.Events.Count());

        var response = await SendAsync("POST", "/api/events", new
        {
            name = "Sneaky Event", eventDate = "2027-01-01", location = "Nowhere", distanceKm = 5, eventType = "Run"
        });

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Equal(before, UseDb(db => db.Events.Count()));
    }
}
