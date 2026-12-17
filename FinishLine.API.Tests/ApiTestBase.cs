using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using FinishLine.API.Data;

namespace FinishLine.API.Tests;

/// <summary>
/// Shared setup for all API tests. Each test gets its own API instance, database and
/// HttpClient (which keeps the session cookie, just like a browser).
/// </summary>
public abstract class ApiTestBase : IDisposable
{
    // Seeded users (see SeedData.cs) - all use the same password
    protected const string SeedPassword = "Password123!";
    protected const string Thabo = "thabo.mokoena@finishline.co.za";  // Organiser 1 - owns events 1 and 2
    protected const string Lindiwe = "lindiwe.dube@finishline.co.za"; // Organiser 2 - owns event 3
    protected const string Sipho = "sipho.nkosi@example.com";      // Participant 1
    protected const string Amahle = "amahle.zulu@example.com";     // Participant 2

    protected static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    protected readonly FinishLineApiFactory Factory;
    protected readonly HttpClient Client;

    protected ApiTestBase()
    {
        Factory = new FinishLineApiFactory();
        Client = Factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost"),
            HandleCookies = true
        });
    }

    /// <summary>Logs in and keeps the session cookie on the client.</summary>
    protected async Task LoginAsync(string email, string password = SeedPassword)
    {
        var response = await Client.PostAsJsonAsync("/api/auth/login", new { email, password });
        response.EnsureSuccessStatusCode();
    }

    /// <summary>Sends a request with any HTTP method. A JSON body is only sent for POST and PUT.</summary>
    protected Task<HttpResponseMessage> SendAsync(string method, string url, object? body = null)
    {
        var request = new HttpRequestMessage(new HttpMethod(method), url);
        if (body != null && (method == "POST" || method == "PUT"))
            request.Content = JsonContent.Create(body);
        return Client.SendAsync(request);
    }

    /// <summary>Smallest byte header that passes the API's PNG signature check.</summary>
    protected static readonly byte[] PngBytes = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0, 0, 0, 0x0D];

    /// <summary>Builds a multipart/form-data body with one file in the "file" field.</summary>
    protected static MultipartFormDataContent FileForm(byte[] bytes, string fileName = "banner.png", string contentType = "image/png")
    {
        var file = new ByteArrayContent(bytes);
        file.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue(contentType);
        return new MultipartFormDataContent { { file, "file", fileName } };
    }

    protected static async Task<T> ReadAsync<T>(HttpResponseMessage response) =>
        (await response.Content.ReadFromJsonAsync<T>(JsonOptions))!;

    /// <summary>Runs a query directly against the test database to check what was saved.</summary>
    protected T UseDb<T>(Func<FinishLineContext, T> query)
    {
        using var scope = Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<FinishLineContext>();
        return query(db);
    }

    public void Dispose()
    {
        Client.Dispose();
        Factory.Dispose();
        GC.SuppressFinalize(this);
    }
}
