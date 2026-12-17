using System.Text.Json.Serialization;
using Azure.Storage.Blobs;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using FinishLine.API.Data;
using FinishLine.API.Services;

var builder = WebApplication.CreateBuilder(args);

// Controllers - enums (Role, EventType, Status) are sent and received as text, e.g. "Organiser"
builder.Services.AddControllers()
    .AddJsonOptions(o => o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));

// Database (EF Core Code-First, SQL Server LocalDB)
builder.Services.AddDbContext<FinishLineContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("FinishLineDb")));

// Azure Blob Storage for event banners and profile pictures (only the API talks to Azure)
builder.Services.Configure<BlobStorageOptions>(builder.Configuration.GetSection(BlobStorageOptions.SectionName));
builder.Services.AddSingleton(sp =>
{
    // Fail fast when storage is down: the SDK default (6 tries, 100 s network timeout) takes longer than
    // the MVC app's 30 s HttpClient timeout, so the user would get a timeout instead of the friendly 503.
    var clientOptions = new BlobClientOptions
    {
        Retry =
        {
            Mode = Azure.Core.RetryMode.Exponential,
            MaxRetries = 2,
            Delay = TimeSpan.FromMilliseconds(500),
            MaxDelay = TimeSpan.FromSeconds(2),
            NetworkTimeout = TimeSpan.FromSeconds(10)
        }
    };
    return new BlobServiceClient(sp.GetRequiredService<IOptions<BlobStorageOptions>>().Value.ConnectionString, clientOptions);
});
builder.Services.AddSingleton<IBlobStorageService, BlobStorageService>();

// Session management - remembers the logged-in user's ID and role between requests
builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession(options =>
{
    options.Cookie.Name = ".FinishLine.Session";
    options.IdleTimeout = TimeSpan.FromMinutes(30);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
    // Development also serves plain HTTP (http://localhost:5003, used by the FinishLine.Web Docker container),
    // so the cookie is only marked Secure when the request is HTTPS. Outside Development it is always Secure.
    options.Cookie.SecurePolicy = builder.Environment.IsDevelopment()
        ? CookieSecurePolicy.SameAsRequest
        : CookieSecurePolicy.Always;
});

// Swagger
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new()
    {
        Title = "FinishLine API",
        Version = "v1",
        Description = "RESTful API for the FinishLine race event management system (PROG6212 POE Parts 2 and 3). " +
                      "It is the only component that talks to SQL Server and Azure Blob Storage; the FinishLine.Web MVC app consumes it.\n\n" +
                      "Images: upload event banners with POST /api/events/{id}/banner and profile pictures with POST /api/users/me/picture " +
                      "(multipart/form-data, field \"file\", JPG/PNG/WebP up to 5 MB). Load them through GET /api/images/{blobName}.\n\n" +
                      "How to test: call POST /api/auth/login first. The session cookie is then sent automatically, " +
                      "so protected endpoints work until you call POST /api/auth/logout. " +
                      "Seeded users (password Password123!): Organisers thabo.mokoena@finishline.co.za and lindiwe.dube@finishline.co.za; " +
                      "Participants sipho.nkosi@example.com and amahle.zulu@example.com."
    });

    // Show the /// <summary> comments from the controllers and DTOs in Swagger
    var xmlFile = $"{System.Reflection.Assembly.GetExecutingAssembly().GetName().Name}.xml";
    c.IncludeXmlComments(Path.Combine(AppContext.BaseDirectory, xmlFile));
});

var app = builder.Build();

app.UseSwagger();
app.UseSwaggerUI();

// In Development the API answers on http://localhost:5003 as well as https://localhost:7086, so the
// FinishLine.Web container can call http://host.docker.internal:5003 (its HttpClient does not follow redirects)
if (!app.Environment.IsDevelopment())
    app.UseHttpsRedirection();

app.UseSession();
app.UseAuthorization();
app.MapControllers();

app.Run();

// Lets the test project start the API in memory (used in the unit testing stage)
public partial class Program { }
