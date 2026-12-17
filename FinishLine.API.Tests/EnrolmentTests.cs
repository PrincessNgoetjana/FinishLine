using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using FinishLine.API.Dtos;
using FinishLine.API.Models;
using Xunit;

namespace FinishLine.API.Tests;

/// <summary>Event enrolment tests - participants can enrol and the link is recorded correctly.</summary>
public class EnrolmentTests : ApiTestBase
{
    [Fact]
    public async Task Enrol_AsParticipant_Returns201_AndRecordsParticipantEventAndCategory()
    {
        await LoginAsync(Amahle); // participant 2

        var response = await Client.PostAsync("/api/events/2/categories/4/enrolments", null);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var body = await ReadAsync<EnrolmentResponse>(response);
        Assert.Equal(2, body.ParticipantId);
        Assert.Equal(2, body.EventId);
        Assert.Equal(4, body.CategoryId);
        Assert.Equal(EnrolmentStatus.Registered, body.Status);

        // Check what was actually saved in the database
        var saved = UseDb(db => db.Enrolments.Include(e => e.Category)
            .Single(e => e.ParticipantID == 2 && e.CategoryID == 4));
        Assert.Equal(EnrolmentStatus.Registered, saved.Status);
        Assert.Equal(2, saved.Category!.EventID);
    }

    [Fact]
    public async Task Enrol_ShowsInMyEnrolments()
    {
        await LoginAsync(Amahle);
        await Client.PostAsync("/api/events/2/categories/4/enrolments", null);

        var response = await Client.GetAsync("/api/enrolments/me");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var mine = await ReadAsync<List<EnrolmentResponse>>(response);
        Assert.Contains(mine, e => e.CategoryId == 4 && e.Status == EnrolmentStatus.Registered);
        Assert.All(mine, e => Assert.Equal(2, e.ParticipantId));
    }

    [Fact]
    public async Task Enrol_InSameCategoryTwice_Returns409_AndKeepsOneEnrolment()
    {
        await LoginAsync(Amahle);
        await Client.PostAsync("/api/events/2/categories/4/enrolments", null);

        var second = await Client.PostAsync("/api/events/2/categories/4/enrolments", null);

        Assert.Equal(HttpStatusCode.Conflict, second.StatusCode);
        Assert.Equal(1, UseDb(db => db.Enrolments.Count(e => e.ParticipantID == 2 && e.CategoryID == 4)));
    }

    [Fact]
    public async Task Enrol_InSecondCategoryOfSameEvent_Returns409()
    {
        await LoginAsync(Sipho); // already enrolled in event 2 via category 3

        var response = await Client.PostAsync("/api/events/2/categories/4/enrolments", null);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task Enrol_InFullCategory_Returns409()
    {
        // Lindiwe adds a category with only one spot to her event (event 3)
        await LoginAsync(Lindiwe);
        var category = await ReadAsync<CategoryResponse>(await Client.PostAsJsonAsync("/api/events/3/categories",
            new { name = "Tiny Category", distanceKm = 5, maxParticipants = 1 }));

        await LoginAsync(Sipho);
        var first = await Client.PostAsync($"/api/events/3/categories/{category.CategoryId}/enrolments", null);

        await LoginAsync(Amahle);
        var second = await Client.PostAsync($"/api/events/3/categories/{category.CategoryId}/enrolments", null);

        Assert.Equal(HttpStatusCode.Created, first.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, second.StatusCode);
    }

    [Fact]
    public async Task Enrol_WithCategoryFromDifferentEvent_Returns404()
    {
        await LoginAsync(Amahle); // category 4 belongs to event 2, not event 1

        var response = await Client.PostAsync("/api/events/1/categories/4/enrolments", null);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Enrol_InEventThatHasAlreadyTakenPlace_Returns400_AndSavesNothing()
    {
        await LoginAsync(Amahle); // event 1 (City Park Fun Run) was held on 18 April 2026
        int before = UseDb(db => db.Enrolments.Count());

        var response = await Client.PostAsync("/api/events/1/categories/1/enrolments", null);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("already taken place", await response.Content.ReadAsStringAsync());
        Assert.Equal(before, UseDb(db => db.Enrolments.Count()));
    }

    [Fact]
    public async Task Enrol_InEventHeldToday_IsStillAllowed()
    {
        await LoginAsync(Lindiwe); // owns event 3
        var today = DateOnly.FromDateTime(DateTime.UtcNow).ToString("yyyy-MM-dd");
        await Client.PutAsJsonAsync("/api/events/3", new
        {
            name = "Coastal Trail Challenge", eventDate = today, location = "Durban, Beachfront",
            distanceKm = 30, eventType = "Run"
        });

        await LoginAsync(Sipho);
        var response = await Client.PostAsync("/api/events/3/categories/6/enrolments", null);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }

    [Fact]
    public async Task SeededEvents_TwoAreUpcoming_AndTheOneWithResultsIsPast()
    {
        var events = await ReadAsync<List<EventResponse>>(await Client.GetAsync("/api/events"));
        var today = DateOnly.FromDateTime(DateTime.UtcNow);

        Assert.True(events.Single(e => e.EventId == 1).EventDate < today);  // holds the seeded results
        Assert.True(events.Single(e => e.EventId == 2).EventDate > today);
        Assert.True(events.Single(e => e.EventId == 3).EventDate > today);
        Assert.All(UseDb(db => db.Results.Select(r => r.Enrolment!.Category!.EventID).ToList()), id => Assert.Equal(1, id));
    }

    [Fact]
    public async Task Enrol_AfterCancelling_ReactivatesSameEnrolment()
    {
        await LoginAsync(Amahle); // seeded enrolment 4 (category 5) is Cancelled

        var response = await Client.PostAsync("/api/events/3/categories/5/enrolments", null);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var rows = UseDb(db => db.Enrolments.Where(e => e.ParticipantID == 2 && e.CategoryID == 5).ToList());
        Assert.Single(rows);
        Assert.Equal(EnrolmentStatus.Registered, rows[0].Status);
    }

    [Fact]
    public async Task CancelEnrolment_Own_Returns204_AndSetsStatusCancelled()
    {
        await LoginAsync(Amahle);
        var enrolment = await ReadAsync<EnrolmentResponse>(await Client.PostAsync("/api/events/2/categories/4/enrolments", null));

        var response = await Client.DeleteAsync($"/api/enrolments/{enrolment.EnrolmentId}");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal(EnrolmentStatus.Cancelled, UseDb(db => db.Enrolments.Single(e => e.EnrolmentID == enrolment.EnrolmentId).Status));
    }

    [Fact]
    public async Task CancelEnrolment_SomeoneElses_Returns403()
    {
        await LoginAsync(Amahle); // enrolment 2 belongs to Sipho

        var response = await Client.DeleteAsync("/api/enrolments/2");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Equal(EnrolmentStatus.Registered, UseDb(db => db.Enrolments.Single(e => e.EnrolmentID == 2).Status));
    }

    [Fact]
    public async Task Organiser_CanViewEnrolmentsForOwnEvent_WithParticipantDetails()
    {
        await LoginAsync(Thabo); // owns event 1

        var response = await Client.GetAsync("/api/events/1/enrolments");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var enrolments = await ReadAsync<List<EnrolmentResponse>>(response);
        Assert.Contains(enrolments, e => e.ParticipantName == "Sipho Nkosi");
        Assert.All(enrolments, e => Assert.Equal(1, e.EventId));
    }

    [Fact]
    public async Task Organiser_CannotViewEnrolmentsForAnotherOrganisersEvent()
    {
        await LoginAsync(Lindiwe); // event 1 belongs to Thabo

        var response = await Client.GetAsync("/api/events/1/enrolments");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }
}
