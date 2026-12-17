using Microsoft.EntityFrameworkCore;
using FinishLine.API.Models;

namespace FinishLine.API.Data;

/// <summary>
/// Seed data matching the Part 1 SQL script.
/// All seeded users have the password: Password123!  (stored only as a hash)
/// </summary>
public static class SeedData
{
    public static void Seed(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Organiser>().HasData(
            new Organiser { OrganiserID = 1, Name = "Thabo Mokoena", Email = "thabo.mokoena@finishline.co.za", Phone = "0711234567",
                PasswordHash = "AQAAAAIAAYagAAAAEIngwT+mUvUtkfyQ1Wi3AHB3yWeqQHN0SPDn/TuEFrh8l9oDlU+xB3se4XvIDyQCjw==" },
            new Organiser { OrganiserID = 2, Name = "Lindiwe Dube", Email = "lindiwe.dube@finishline.co.za", Phone = "0827654321",
                PasswordHash = "AQAAAAIAAYagAAAAEJeVmPYx2KnbgIUcyRkN//ABPsmcSzxvOKy0CeSt+fSxoxRtJMpg3zL7miX890jVSw==" }
        );

        modelBuilder.Entity<Participant>().HasData(
            new Participant { ParticipantID = 1, Name = "Sipho Nkosi", Email = "sipho.nkosi@example.com", DateOfBirth = new DateOnly(1995, 3, 14),
                PasswordHash = "AQAAAAIAAYagAAAAEKHHTnGUCHs6D7uTHbJMmZc5TEEout55n3i782ygbxOUYva/3nstDjrcFHWFIq1QrA==" },
            new Participant { ParticipantID = 2, Name = "Amahle Zulu", Email = "amahle.zulu@example.com", DateOfBirth = new DateOnly(1998, 11, 2),
                PasswordHash = "AQAAAAIAAYagAAAAEOciEhCVx5mMcDrN03GD7oLZ/aEvREEDgGwpsmnghuAVoMf3rhFfNuxGgaFI2JC8iw==" }
        );

        modelBuilder.Entity<Event>().HasData(
            new Event { EventID = 1, OrganiserID = 1, Name = "City Park Fun Run", EventDate = new DateOnly(2026, 4, 18),
                Location = "Pretoria, City Park", Description = "A family-friendly annual fun run through the city park.",
                DistanceKm = 10.00m, EventType = EventType.Run },
            // Event 1 has already taken place (it holds the seeded results); events 2 and 3 are upcoming
            new Event { EventID = 2, OrganiserID = 1, Name = "Sunrise Half Marathon", EventDate = new DateOnly(2027, 2, 13),
                Location = "Johannesburg, Emmarentia", Description = "A scenic half marathon starting at sunrise.",
                DistanceKm = 21.10m, EventType = EventType.Run },
            new Event { EventID = 3, OrganiserID = 2, Name = "Coastal Trail Challenge", EventDate = new DateOnly(2027, 4, 17),
                Location = "Durban, Beachfront", Description = "A trail running event along the Durban coastline.",
                DistanceKm = 30.00m, EventType = EventType.Run }
        );

        modelBuilder.Entity<Category>().HasData(
            new Category { CategoryID = 1, EventID = 1, Name = "5km Fun Run", DistanceKm = 5.00m, MaxParticipants = 200 },
            new Category { CategoryID = 2, EventID = 1, Name = "10km Run", DistanceKm = 10.00m, MaxParticipants = 150 },
            new Category { CategoryID = 3, EventID = 2, Name = "21.1km Half", DistanceKm = 21.10m, MaxParticipants = 300 },
            new Category { CategoryID = 4, EventID = 2, Name = "10km Run", DistanceKm = 10.00m, MaxParticipants = 200 },
            new Category { CategoryID = 5, EventID = 3, Name = "15km Trail", DistanceKm = 15.00m, MaxParticipants = 100 },
            new Category { CategoryID = 6, EventID = 3, Name = "30km Trail", DistanceKm = 30.00m, MaxParticipants = 80 }
        );

        modelBuilder.Entity<Enrolment>().HasData(
            new Enrolment { EnrolmentID = 1, ParticipantID = 1, CategoryID = 1, EnrolmentDate = new DateTime(2026, 3, 1, 9, 0, 0, DateTimeKind.Utc), Status = EnrolmentStatus.Registered },
            new Enrolment { EnrolmentID = 2, ParticipantID = 1, CategoryID = 3, EnrolmentDate = new DateTime(2026, 5, 1, 9, 0, 0, DateTimeKind.Utc), Status = EnrolmentStatus.Registered },
            new Enrolment { EnrolmentID = 3, ParticipantID = 2, CategoryID = 2, EnrolmentDate = new DateTime(2026, 3, 5, 14, 30, 0, DateTimeKind.Utc), Status = EnrolmentStatus.Registered },
            new Enrolment { EnrolmentID = 4, ParticipantID = 2, CategoryID = 5, EnrolmentDate = new DateTime(2026, 8, 1, 11, 15, 0, DateTimeKind.Utc), Status = EnrolmentStatus.Cancelled }
        );

        modelBuilder.Entity<Result>().HasData(
            new Result { ResultID = 1, EnrolmentID = 1, FinishTime = new TimeSpan(0, 24, 32), Position = 5, Status = ResultStatus.Finished },
            new Result { ResultID = 2, EnrolmentID = 3, FinishTime = new TimeSpan(0, 52, 10), Position = 12, Status = ResultStatus.Finished }
        );
    }
}
