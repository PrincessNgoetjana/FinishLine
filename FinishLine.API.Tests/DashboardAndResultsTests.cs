using System.Net;
using System.Net.Http.Json;
using FinishLine.API.Dtos;
using FinishLine.API.Models;
using Xunit;

namespace FinishLine.API.Tests;

/// <summary>Part 3 additions: EnrolmentCount for the organiser dashboard and TotalFinishers for results.</summary>
public class DashboardAndResultsTests : ApiTestBase
{
    // ---------- EnrolmentCount ----------

    [Fact]
    public async Task MyEvents_IncludeEnrolmentCount_FromSeedData()
    {
        await LoginAsync(Thabo);

        var events = await ReadAsync<List<EventResponse>>(await Client.GetAsync("/api/events/mine"));

        Assert.Equal(2, events.Single(e => e.EventId == 1).EnrolmentCount); // Sipho (cat 1) + Amahle (cat 2)
        Assert.Equal(1, events.Single(e => e.EventId == 2).EnrolmentCount); // Sipho (cat 3)
    }

    [Fact]
    public async Task EnrolmentCount_IgnoresCancelledEnrolments()
    {
        await LoginAsync(Lindiwe); // event 3 only has Amahle's cancelled enrolment

        var events = await ReadAsync<List<EventResponse>>(await Client.GetAsync("/api/events/mine"));

        Assert.Equal(0, events.Single(e => e.EventId == 3).EnrolmentCount);
    }

    [Fact]
    public async Task EnrolmentCount_GoesUpOnEnrol_AndDownOnCancel()
    {
        await LoginAsync(Amahle);
        var enrolment = await ReadAsync<EnrolmentResponse>(await Client.PostAsync("/api/events/2/categories/4/enrolments", null));
        int afterEnrol = (await ReadAsync<EventResponse>(await Client.GetAsync("/api/events/2"))).EnrolmentCount;

        await Client.DeleteAsync($"/api/enrolments/{enrolment.EnrolmentId}");
        int afterCancel = (await ReadAsync<EventResponse>(await Client.GetAsync("/api/events/2"))).EnrolmentCount;

        Assert.Equal(2, afterEnrol);
        Assert.Equal(1, afterCancel);
    }

    // ---------- TotalFinishers ----------

    [Fact]
    public async Task MyResults_IncludeTotalFinishers()
    {
        await LoginAsync(Sipho);

        var results = await ReadAsync<List<ResultResponse>>(await Client.GetAsync("/api/results/me"));

        var result = Assert.Single(results);
        Assert.Equal(1, result.CategoryId);
        Assert.Equal(1, result.TotalFinishers);
    }

    [Fact]
    public async Task TotalFinishers_CountsFinishedResults_ButNotDnfOrDsq()
    {
        // Two new runners enrol in category 1 of event 1 (already held, so results can be captured)
        int finisherEnrolment = await RegisterAndEnrolAsync("finisher@test.com");
        int dnfEnrolment = await RegisterAndEnrolAsync("dnf@test.com");

        await LoginAsync(Thabo);
        var finished = await Client.PostAsJsonAsync("/api/events/1/categories/1/results",
            new { enrolmentId = finisherEnrolment, finishTime = "00:26:00", position = 6, status = "Finished" });
        var dnf = await Client.PostAsJsonAsync("/api/events/1/categories/1/results",
            new { enrolmentId = dnfEnrolment, status = "DNF" });

        Assert.Equal(HttpStatusCode.Created, finished.StatusCode);
        Assert.Equal(HttpStatusCode.Created, dnf.StatusCode);

        var leaderboard = await ReadAsync<List<ResultResponse>>(await Client.GetAsync("/api/events/1/categories/1/results"));
        Assert.Equal(3, leaderboard.Count);
        Assert.All(leaderboard, r => Assert.Equal(2, r.TotalFinishers)); // Sipho + the new finisher
        Assert.Contains(leaderboard, r => r.Status == ResultStatus.DNF && r.Position == null);
    }

    [Fact]
    public async Task TotalFinishers_IsPerCategory()
    {
        var leaderboard1 = await ReadAsync<List<ResultResponse>>(await Client.GetAsync("/api/events/1/categories/1/results"));
        var leaderboard3 = await ReadAsync<List<ResultResponse>>(await Client.GetAsync("/api/events/2/categories/3/results"));

        Assert.All(leaderboard1, r => Assert.Equal(1, r.TotalFinishers));
        Assert.Empty(leaderboard3);
    }

    // ---------- Swagger ----------

    [Fact]
    public async Task Swagger_DocumentsTheNewPart3Endpoints()
    {
        var json = await Client.GetStringAsync("/swagger/v1/swagger.json");

        Assert.Contains("/api/events/{id}/banner", json);
        Assert.Contains("/api/users/me/picture", json);
        Assert.Contains("/api/images/{blobName}", json);
        Assert.Contains("multipart/form-data", json);
        Assert.Contains("totalFinishers", json);
        Assert.Contains("enrolmentCount", json);
    }

    /// <summary>
    /// Registers a runner and gives them an enrolment in category 1 of event 1. Event 1 has already
    /// taken place, so the API no longer accepts new enrolments for it - the enrolment is set up
    /// directly in the test database, as if it had been made before the race.
    /// </summary>
    private async Task<int> RegisterAndEnrolAsync(string email)
    {
        var registered = await ReadAsync<AuthResponse>(await Client.PostAsJsonAsync("/api/auth/register",
            new { name = email, email, password = SeedPassword, role = "Participant" }));

        return UseDb(db =>
        {
            var enrolment = new Enrolment
            {
                ParticipantID = registered.UserId,
                CategoryID = 1,
                EnrolmentDate = new DateTime(2026, 4, 1, 9, 0, 0, DateTimeKind.Utc),
                Status = EnrolmentStatus.Registered
            };
            db.Enrolments.Add(enrolment);
            db.SaveChanges();
            return enrolment.EnrolmentID;
        });
    }
}
