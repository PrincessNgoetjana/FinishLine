# FinishLine: Race Event Management System

[![Build and Test](https://github.com/PrincessNgoetjana/finishline/actions/workflows/build-and-test.yml/badge.svg)](https://github.com/PrincessNgoetjana/finishline/actions/workflows/build-and-test.yml)

**FinishLine** is a race event management system. Organisers create running, walking and cycling events with age or distance categories and capture results; Participants browse events, enrol in a category and follow their race history.

It is a full-stack .NET solution: a **RESTful Web API** with EF Core and SQL Server, an **ASP.NET Core MVC** front end that consumes it, image uploads to **Azure Blob Storage**, a **Docker** container for the front end, **97 xUnit tests** and a **GitHub Actions** CI pipeline that builds and tests everything on every push.

**Tech stack:** C# · .NET 10 · ASP.NET Core Web API and MVC · Entity Framework Core · SQL Server · Azure Blob Storage · Docker · xUnit · GitHub Actions · Bootstrap 5

## Quick Start

1. Start blob storage (Azurite) with Docker: `docker compose up -d azurite`
2. Open `FinishLine.API.slnx` in Visual Studio and run `Update-Database` in **Package Manager Console** (default project `FinishLine.API`).
3. Right-click the solution → **Configure Startup Projects** → **Multiple startup projects** → set **FinishLine.API** and **FinishLine.Web** to **Start** (both `https`).
4. Press **Start**. The MVC app opens at https://localhost:7080.

The app still works without blob storage; only image uploads show a friendly "image storage is unavailable" warning. More detail is in [How to run locally](#how-to-run-locally).

## Solution overview

| Project | What it is |
|---|---|
| **FinishLine.API** | The RESTful Web API (.NET 10, EF Core Code-First, SQL Server LocalDB), including event banner and profile picture uploads to Azure Blob Storage. It is the **only** component that talks to the database and to Azure. |
| **FinishLine.Web** | The ASP.NET Core MVC front end. It gets **all** of its data from FinishLine.API through a typed `HttpClient` (`FinishLineApiClient`). It has no database access, no Azure access and no copied business logic: rules such as "category full" or "already enrolled" are checked by the API, and the MVC app shows the API's messages. |
| **FinishLine.API.Tests** | xUnit tests that start the real API in memory (`WebApplicationFactory`) with an EF Core in-memory database and a fake blob store. |

```
Browser ──► FinishLine.Web (MVC, session) ──► FinishLine.API (REST, session cookie) ──► SQL Server LocalDB
                                                                              └──► Azure Blob Storage
```

## CI/CD

Every push and pull request runs [`.github/workflows/build-and-test.yml`](.github/workflows/build-and-test.yml) on GitHub Actions. It:

1. restores and builds the whole solution (API, MVC app and tests) in Release mode,
2. runs all unit tests,
3. builds the MVC project on its own (**Build MVC project**),
4. builds the FinishLine.Web Docker image (**Build Docker image**).

The badge at the top shows the result of the latest run.

## How to run locally

### Prerequisites

- Visual Studio 2026 (or 2022 with the .NET 10 SDK)
- SQL Server LocalDB (installed with Visual Studio)
- Blob storage for image uploads, either:
  - **Azurite** (local Azure Storage emulator): `docker compose up -d azurite`, or `npm install -g azurite`, then `azurite --silent --location .azurite`. The API's default connection string `UseDevelopmentStorage=true` points at Azurite, **or**
  - an **Azure Storage account**: set its connection string without committing it, e.g. as an environment variable `BlobStorage__ConnectionString`.

Without blob storage everything works except uploading pictures; the app then shows "image storage is unavailable" instead of failing.

### Steps

1. Open `FinishLine.API.slnx` in Visual Studio.
2. In **Package Manager Console** (default project `FinishLine.API`), run:
   ```
   Update-Database
   ```
   This creates `FinishLineDB` on `(localdb)\MSSQLLocalDB` from the EF Core migrations, including the seed data.
3. Right-click the solution → **Configure Startup Projects** → **Multiple startup projects** → set **FinishLine.API** and **FinishLine.Web** to **Start** (both with the `https` profile).
4. Press **F5**.

| App | URL |
|---|---|
| FinishLine.Web (MVC) | https://localhost:7080 |
| FinishLine.API | https://localhost:7086 (also http://localhost:5003) |
| Swagger | https://localhost:7086/swagger |

The MVC app finds the API through `ApiSettings:BaseUrl` in `FinishLine.Web/appsettings.json` (`https://localhost:7086`).

Run the tests with **Test → Test Explorer → Run All**, or `dotnet test FinishLine.API.slnx`.

### Seeded test users (password for all: `Password123!`)

| Role | Email | Owns / enrolled in |
|---|---|---|
| Organiser | thabo.mokoena@finishline.co.za | Events 1 and 2 |
| Organiser | lindiwe.dube@finishline.co.za | Event 3 |
| Participant | sipho.nkosi@example.com | Categories 1 and 3 |
| Participant | amahle.zulu@example.com | Category 2 (category 5 cancelled) |

### Seeded events

| Event | Date | Organiser | Categories | Notes |
|---|---|---|---|---|
| 1. City Park Fun Run | 18 Apr 2026 (past) | Thabo | 1: 5km Fun Run, 2: 10km Run | Has results for Sipho and Amahle, so My Results has data |
| 2. Sunrise Half Marathon | 13 Feb 2027 | Thabo | 3: 21.1km Half, 4: 10km Run | Upcoming, open for enrolment |
| 3. Coastal Trail Challenge | 17 Apr 2027 | Lindiwe | 5: 15km Trail, 6: 30km Trail | Upcoming, open for enrolment |

## Running the MVC app in Docker

The MVC app runs in a Docker container; the API keeps running on the host (it uses LocalDB and Blob Storage on your machine).

1. Start the API on the host: `dotnet run --project FinishLine.API --launch-profile https` (or F5 in Visual Studio).
2. Start the MVC app with **one command** from the repository root:
   ```
   docker compose up --build
   ```
3. Open **http://localhost:8080**.

The equivalent plain Docker commands are:

```
docker build -f FinishLine.Web/Dockerfile -t finishline-web .
docker run --rm -p 8080:8080 -e ApiSettings__BaseUrl=http://host.docker.internal:5003 -e ApiSettings__PublicBaseUrl=http://localhost:5003 --add-host=host.docker.internal:host-gateway finishline-web
```

How it works:

- `FinishLine.Web/Dockerfile` is a multi-stage build: the .NET 10 SDK image restores (project file first, for layer caching) and publishes a Release build; the much smaller ASP.NET Core runtime image runs it as the non-root `app` user on port 8080.
- Inside the container the app serves plain HTTP on port 8080, so it skips HTTPS redirection and HSTS (detected with `DOTNET_RUNNING_IN_CONTAINER`).
- The container calls the API at `http://host.docker.internal:5003` (set with `ApiSettings__BaseUrl`). The API only redirects to HTTPS outside Development, so this plain HTTP address works while you develop.
- Images (banners, profile pictures) are loaded by the **browser** from the API's `GET /api/images/{blobName}` endpoint, because the blob container is private. The browser can't use `host.docker.internal`, so image links use `ApiSettings__PublicBaseUrl` (`http://localhost:5003`). When it isn't set (e.g. in Visual Studio) they use `ApiSettings:BaseUrl`.
- The container behaves exactly like the app run from Visual Studio: same pages, same API, same session handling.

## Features by role

### Everyone (guests)

- Browse **upcoming events** as cards (banner, date, location, type, distance, number enrolled), soonest first
- **Filter** by location, event type (Run/Walk/Cycle) and date range; the filters stay in the URL
- **Event details** with the organiser, description and every category's distance, maximum participants and spots left
- **Register** as an Organiser or a Participant (phone for organisers, date of birth for participants) and **log in**

### Participant

| Feature | Page |
|---|---|
| Enrol in a category (full categories are disabled; the API rejects duplicates and full categories) | Event details |
| See and cancel enrolments, split into Upcoming and Past, with colour-coded statuses | My Enrolments |
| Race history with finish time, position ("47th out of 312 finishers") and status, plus best position, fastest time and races completed | My Results |
| Update name and date of birth, upload a profile picture | Profile |

### Organiser

| Feature | Page |
|---|---|
| Summary cards (total events, total enrolments, upcoming events, next event date) and a table of the organiser's events with an Upcoming/Past badge, upcoming first | Dashboard |
| Create, edit and delete events (name, description, date, location, distance, type), with a confirmation before deleting | My Events → Create / Edit |
| Upload or replace an event banner on the create and edit forms (if the upload fails, the event is still saved and a warning is shown) | My Events → Create / Edit |
| Add, edit and delete categories with distance and maximum participants; see enrolled and spots left | My Events → Categories |
| See who has enrolled (name, email, category, date, colour-coded status), filtered by category and status | My Events → Enrolments |
| Capture and correct results per category (finish time, position, Finished/DNF/DSQ), disabled until the event date, with the leaderboard below | My Events → Results |
| Update name and phone, upload a profile picture | Profile |

Organisers can only open and change their own events; the API checks ownership on every change.

### Security and error handling

- The API keeps the user logged in with a session cookie; the MVC app stores that cookie in its own session and a `DelegatingHandler` forwards it on every API call, so users never share a session.
- `[RequireRole]` sends guests to the login page (and back afterwards) and shows **Access denied** for the wrong role. The API checks every call again.
- An expired session (API returns 401) clears the MVC session and sends the user to log in.
- API errors are shown as friendly messages in the form or as an alert. If the API is down or slow, users see "The FinishLine service is currently unavailable" instead of an error.
- Custom **404**, **403** and **error** pages (`UseExceptionHandler` and `UseStatusCodePagesWithReExecute`); exception details and stack traces are never shown.

## Azure Blob Storage

Event banners and profile pictures are uploaded **MVC → API → Blob Storage**:

1. The user picks a JPG, PNG or WebP image (up to 5 MB) on the Profile page or the event form.
2. FinishLine.Web posts it as `multipart/form-data` (field `file`) to `POST /api/users/me/picture` or `POST /api/events/{id}/banner`.
3. FinishLine.API checks the type and size, uploads it to the `finishline-images` container, deletes the previous image and saves the blob URL (`ProfilePictureUrl` / `BannerImageUrl`).
4. The MVC app shows the image from that URL. The MVC app never holds Azure credentials.

## UI design

The whole app uses one theme in `FinishLine.Web/wwwroot/css/site.css`, built from CSS custom properties that override Bootstrap 5.3, so every page has the same colours, fonts, spacing, cards, tables, forms, buttons and alerts.

| | |
|---|---|
| **Primary** | Electric blue `#1E5BFF` (buttons, navbar underline, highlights); links use the darker `#1446D6` |
| **Secondary** | Deep navy `#0B1F4D` (navbar, hero, footer, table headers) |
| **Accent** | Bright yellow `#FFD400` (active menu item, hero highlight, "Create an account" button), always with navy text |
| **Event types** | Run = blue, Walk = teal `#0F766E`, Cycle = yellow |
| **Headings** | Barlow Condensed (Google Fonts), uppercase for page titles |
| **Body text** | Inter (Google Fonts) |

Contrast (WCAG 2.1): white on blue is 5.3:1 and white on the darker blue is 7.3:1 (AA for normal text); navy on yellow is 11.1:1 and white on navy is 15.9:1 (AAA); white on teal is 5.5:1 (AA).

Fonts load with `font-display: swap`, so a system font shows until they arrive. Shared partials keep pages consistent: `_PageHeader` (title, subtitle, actions), `_EmptyState`, `_EventCard`, the status badge partials and `_StatusLegend`. The layout is responsive: the navbar collapses into a menu button on small screens and every table scrolls sideways when it does not fit.

### Status colours

The API uses the enrolment statuses **Registered** and **Cancelled**, so Registered is green and Cancelled is red. A legend is shown above the tables.

| Status | Colour |
|---|---|
| Registered | Green |
| Cancelled | Red |
| Finished | Green |
| DNF (did not finish) | Amber |
| DSQ (disqualified) | Red |

## Screenshots

<!-- Add a screenshot under each heading: drag the image into this file while editing it on GitHub. -->

### Home

### Event details

### My Enrolments

### My Results

### Profile

### Organiser dashboard

### Event form

### Results entry

### App running in Docker

### Successful CI run

## Authentication and role-based access (API)

- **Registration:** `POST /api/auth/register` takes the user's details and a `role` (`Organiser` or `Participant`). Organisers and participants are stored in separate tables, so the role decides which table the account is saved in. An email address can only be registered once across both tables.
- **Password hashing:** passwords are hashed with ASP.NET Core Identity's `PasswordHasher` (PBKDF2 with a random salt). Only the hash is stored.
- **Session management:** on login the user's ID, role and name are stored in an ASP.NET Core session (cookie `.FinishLine.Session`, 30-minute idle timeout), which keeps the user authenticated for all following requests.
- **Access control:** a custom `[SessionAuthorize]` filter protects non-public endpoints. No session → **401 Unauthorized**; wrong role → **403 Forbidden**. Organisers can also only manage *their own* events, categories and results (403 otherwise).

**Testing in Swagger:** call `POST /api/auth/login` first. The session cookie is then sent automatically with every request until `POST /api/auth/logout`.

## Endpoints

| Method | Route | Access | Purpose |
|---|---|---|---|
| POST | /api/auth/register | Public | Register as Organiser or Participant |
| POST | /api/auth/login | Public | Log in and start a session |
| POST | /api/auth/logout | Any logged-in user | End the session |
| GET | /api/users/me | Any logged-in user | View own profile |
| PUT | /api/users/me | Any logged-in user | Update own profile |
| POST | /api/users/me/picture | Any logged-in user | Upload a profile picture (multipart, field `file`) |
| GET | /api/events | Public | List events (filters: location, eventType, fromDate, toDate) |
| GET | /api/events/{id} | Public | Event details |
| GET | /api/events/mine | Organiser | Organiser's own events |
| POST | /api/events | Organiser | Create event |
| PUT | /api/events/{id} | Organiser (owner) | Update event |
| DELETE | /api/events/{id} | Organiser (owner) | Delete event |
| POST | /api/events/{id}/banner | Organiser (owner) | Upload an event banner (multipart, field `file`) |
| GET | /api/images/{blobName} | Public | Load an uploaded image |
| GET | /api/events/{eventId}/categories | Public | List categories |
| GET | /api/events/{eventId}/categories/{categoryId} | Public | Category details |
| POST | /api/events/{eventId}/categories | Organiser (owner) | Add category |
| PUT | /api/events/{eventId}/categories/{categoryId} | Organiser (owner) | Update category |
| DELETE | /api/events/{eventId}/categories/{categoryId} | Organiser (owner) | Delete category |
| POST | /api/events/{eventId}/categories/{categoryId}/enrolments | Participant | Enrol in a category |
| DELETE | /api/enrolments/{enrolmentId} | Participant (own) | Cancel enrolment |
| GET | /api/enrolments/me | Participant | Own enrolments |
| GET | /api/events/{eventId}/enrolments | Organiser (owner) | All enrolments for an event |
| POST | /api/events/{eventId}/categories/{categoryId}/results | Organiser (owner) | Capture a result |
| PUT | /api/results/{resultId} | Organiser (owner) | Correct a result |
| GET | /api/events/{eventId}/categories/{categoryId}/results | Public | Category leaderboard |
| GET | /api/results/me | Participant | Own results |

Every endpoint is documented in Swagger with its purpose, request body and possible responses.

## Design decisions

| Decision | Why |
|---|---|
| Organisers and participants are stored in **separate tables** | Each role has its own fields (phone for organisers, date of birth for participants); one email can only be registered once across both |
| Login uses **server-side session management** (cookie) | The MVC app stores the API session cookie and forwards it on every call, so users never share a session |
| Enrolment cancellation sets `Status = 'Cancelled'` instead of deleting the row | Keeps enrolment history |
| The front end (**FinishLine.Web**) has no database or Azure access | All data and business rules live in the API; the MVC app only shows the API's results and messages |
| Images go **MVC → API → Blob Storage**, and the blob container is private | Azure credentials stay in the API only; images are served through `GET /api/images/{blobName}` |
| `EnrolmentCount` on events and `TotalFinishers` on results | Shows how many people are enrolled, and positions as "47th out of 312 finishers" |
| The API only redirects to HTTPS **outside Development** | The Docker container calls the API over plain HTTP during development and its `HttpClient` does not follow redirects |
| The API session cookie is always `Secure` outside Development | Keeps production secure while plain HTTP works during development |
| Enrolling in a past event, or registering with a future date of birth, returns **400** | Enrolment closes once the race date has passed (an event on today's date can still be entered) |
| CI builds the API, the MVC project and the Docker image, and runs all tests | Proves on every push that the whole solution and its container build |

## Unit tests (`FinishLine.API.Tests`)

xUnit tests start the real API in memory (`WebApplicationFactory`) with an EF Core in-memory database, so the session and role checks are exercised exactly as in Swagger. They cover success and failure cases for:

- **Registration and login:** hashed password storage, duplicate email (409), invalid data (400), wrong password (401), session ending on logout
- **Event management:** organisers create, update and delete their own events; invalid data (400); other organisers' events (403)
- **Role rejection:** participants blocked from organiser endpoints, organisers blocked from participant endpoints (403), anonymous users blocked from protected endpoints (401), public endpoints open
- **Enrolments:** enrolment recorded with the correct participant, event and category; duplicates, full categories, past events and wrong event rejected; cancel and re-enrol
- **Images:** banner and profile picture uploads with a fake blob store, wrong file types and sizes rejected
- **Counts:** `EnrolmentCount` on events and `TotalFinishers` on results

## Project structure

```
FinishLine.API/            Web API project
  Auth/                 Session keys, [SessionAuthorize] filter, base controller
  Controllers/          Auth, Users, Events, Categories, Enrolments, Results, Images
  Data/                 FinishLineContext and seed data
  Dtos/                 Request/response models
  Migrations/           EF Core Code-First migrations
  Models/               Entity classes matching the ERD
  Services/             Password hashing, Blob Storage, image upload rules
FinishLine.Web/            ASP.NET Core MVC front end
  Controllers/          Home, Account, Events, Participant, Organiser (events, categories, enrolments, results), Profile, Error
  Infrastructure/       Session helpers, [RequireRole] filter, API cookie handler, display formatting
  Models/               View models and mirrors of the API's DTOs
  Services/             FinishLineApiClient (typed HttpClient) and ApiResult
  Views/                Razor views and shared partials
  wwwroot/css/site.css  FinishLine theme
  Dockerfile            Multi-stage Docker build
FinishLine.API.Tests/      xUnit API tests
docker-compose.yml      Starts FinishLine.Web in Docker
.github/workflows/      GitHub Actions CI
```

## Tools and references

- Visual Studio 2026, .NET 10, ASP.NET Core Web API and MVC
- Entity Framework Core 10 (SQL Server provider, InMemory provider for tests)
- Azure.Storage.Blobs, Azurite
- Bootstrap 5.3, jQuery Validation (unobtrusive client-side validation), Google Fonts (Barlow Condensed, Inter)
- Swashbuckle.AspNetCore (Swagger UI)
- xUnit and Microsoft.AspNetCore.Mvc.Testing
- Docker and Docker Compose
- GitHub Actions
- Microsoft Learn: ASP.NET Core sessions, `IHttpClientFactory` and typed clients, EF Core Code-First migrations, integration tests with WebApplicationFactory, Azure Blob Storage client library, containerising ASP.NET Core apps
