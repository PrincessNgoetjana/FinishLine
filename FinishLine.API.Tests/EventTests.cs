using System.Net;
using System.Net.Http.Json;
using FinishLine.API.Dtos;
using FinishLine.API.Models;
using Xunit;

namespace FinishLine.API.Tests;

/// <summary>Event management tests - Organisers can manage their own events; everyone can view.</summary>
public class EventTests : ApiTestBase
{
    private static object NewEvent(string name = "Test City Marathon") => new
    {
        name, eventDate = "2027-03-14", location = "Pretoria, Union Buildings",
        description = "Test event", distanceKm = 42.2, eventType = "Run"
    };

    [Fact]
    public async Task GetEvents_WithoutLogin_Returns200_WithSeededEvents()
    {
        var response = await Client.GetAsync("/api/events");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var events = await ReadAsync<List<EventResponse>>(response);
        Assert.True(events.Count >= 3);
    }

    [Fact]
    public async Task GetEvent_WithUnknownId_Returns404()
    {
        var response = await Client.GetAsync("/api/events/9999");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task CreateEvent_AsOrganiser_Returns201_AndSavesEvent()
    {
        await LoginAsync(Thabo);

        var response = await Client.PostAsJsonAsync("/api/events", NewEvent());

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var created = await ReadAsync<EventResponse>(response);
        Assert.Equal(1, created.OrganiserId);
        Assert.Equal(EventType.Run, created.EventType);
        Assert.True(UseDb(db => db.Events.Any(e => e.Name == "Test City Marathon" && e.OrganiserID == 1)));
    }

    [Fact]
    public async Task CreateEvent_WithInvalidData_Returns400()
    {
        await LoginAsync(Thabo);

        var response = await Client.PostAsJsonAsync("/api/events", new
        {
            name = "", eventDate = "2027-03-14", location = "Pretoria", distanceKm = 0, eventType = "Run"
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task CreateEvent_WithoutLogin_Returns401_AndSavesNothing()
    {
        int before = UseDb(db => db.Events.Count());

        var response = await Client.PostAsJsonAsync("/api/events", NewEvent());

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal(before, UseDb(db => db.Events.Count()));
    }

    [Fact]
    public async Task UpdateEvent_OwnEvent_Returns200_AndSavesChanges()
    {
        await LoginAsync(Thabo);

        var response = await Client.PutAsJsonAsync("/api/events/1", new
        {
            name = "Updated Fun Run", eventDate = "2026-04-18", location = "Pretoria, City Park",
            distanceKm = 5, eventType = "Walk"
        });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var saved = UseDb(db => db.Events.Single(e => e.EventID == 1));
        Assert.Equal("Updated Fun Run", saved.Name);
        Assert.Equal(EventType.Walk, saved.EventType);
    }

    [Fact]
    public async Task UpdateEvent_AnotherOrganisersEvent_Returns403_AndChangesNothing()
    {
        await LoginAsync(Thabo); // event 3 belongs to Lindiwe

        var response = await Client.PutAsJsonAsync("/api/events/3", NewEvent("Hijacked"));

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Equal("Coastal Trail Challenge", UseDb(db => db.Events.Single(e => e.EventID == 3).Name));
    }

    [Fact]
    public async Task DeleteEvent_OwnEvent_Returns204_AndRemovesEvent()
    {
        await LoginAsync(Thabo);
        var created = await ReadAsync<EventResponse>(await Client.PostAsJsonAsync("/api/events", NewEvent("To Delete")));

        var response = await Client.DeleteAsync($"/api/events/{created.EventId}");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.False(UseDb(db => db.Events.Any(e => e.EventID == created.EventId)));
    }

    [Fact]
    public async Task DeleteEvent_AnotherOrganisersEvent_Returns403_AndKeepsEvent()
    {
        await LoginAsync(Lindiwe); // event 1 belongs to Thabo

        var response = await Client.DeleteAsync("/api/events/1");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.True(UseDb(db => db.Events.Any(e => e.EventID == 1)));
    }

    [Fact]
    public async Task GetMyEvents_AsOrganiser_ReturnsOnlyOwnEvents()
    {
        await LoginAsync(Lindiwe);

        var response = await Client.GetAsync("/api/events/mine");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var events = await ReadAsync<List<EventResponse>>(response);
        Assert.NotEmpty(events);
        Assert.All(events, e => Assert.Equal(2, e.OrganiserId));
    }
}
