using Microsoft.EntityFrameworkCore;
using FinishLine.API.Models;

namespace FinishLine.API.Data;

/// <summary>
/// EF Core database context (Code-First). Tables, keys, relationships and
/// constraints match the Part 1 ERD and SQL script.
/// </summary>
public class FinishLineContext : DbContext
{
    public FinishLineContext(DbContextOptions<FinishLineContext> options) : base(options) { }

    public DbSet<Organiser> Organisers => Set<Organiser>();
    public DbSet<Participant> Participants => Set<Participant>();
    public DbSet<Event> Events => Set<Event>();
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Enrolment> Enrolments => Set<Enrolment>();
    public DbSet<Result> Results => Set<Result>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Unique emails (UQ_Organisers_Email, UQ_Participants_Email)
        modelBuilder.Entity<Organiser>().HasIndex(o => o.Email).IsUnique();
        modelBuilder.Entity<Participant>().HasIndex(p => p.Email).IsUnique();

        // Organisers (1) --- (M) Events
        modelBuilder.Entity<Event>(e =>
        {
            e.Property(x => x.EventType).HasConversion<string>().HasMaxLength(10);
            e.HasOne(x => x.Organiser)
             .WithMany(o => o.Events)
             .HasForeignKey(x => x.OrganiserID)
             .OnDelete(DeleteBehavior.Restrict);
            e.ToTable(t =>
            {
                t.HasCheckConstraint("CK_Events_DistanceKm", "[DistanceKm] > 0");
                t.HasCheckConstraint("CK_Events_EventType", "[EventType] IN ('Run','Walk','Cycle')");
            });
        });

        // Events (1) --- (M) Categories
        modelBuilder.Entity<Category>(c =>
        {
            c.HasOne(x => x.Event)
             .WithMany(e => e.Categories)
             .HasForeignKey(x => x.EventID)
             .OnDelete(DeleteBehavior.Cascade);
            c.ToTable(t =>
            {
                t.HasCheckConstraint("CK_Categories_DistanceKm", "[DistanceKm] > 0");
                t.HasCheckConstraint("CK_Categories_MaxParticipants", "[MaxParticipants] > 0");
            });
        });

        // Participants (1) --- (M) Enrolments, Categories (1) --- (M) Enrolments
        modelBuilder.Entity<Enrolment>(en =>
        {
            en.Property(x => x.Status).HasConversion<string>().HasMaxLength(20);
            en.HasIndex(x => new { x.ParticipantID, x.CategoryID }).IsUnique();
            en.HasOne(x => x.Participant)
              .WithMany(p => p.Enrolments)
              .HasForeignKey(x => x.ParticipantID)
              .OnDelete(DeleteBehavior.Restrict);
            en.HasOne(x => x.Category)
              .WithMany(c => c.Enrolments)
              .HasForeignKey(x => x.CategoryID)
              .OnDelete(DeleteBehavior.Cascade);
            en.ToTable(t => t.HasCheckConstraint("CK_Enrolments_Status", "[Status] IN ('Registered','Cancelled')"));
        });

        // Enrolments (1) --- (0..1) Results
        modelBuilder.Entity<Result>(r =>
        {
            r.Property(x => x.Status).HasConversion<string>().HasMaxLength(20);
            r.HasIndex(x => x.EnrolmentID).IsUnique();
            r.HasOne(x => x.Enrolment)
             .WithOne(e => e.Result)
             .HasForeignKey<Result>(x => x.EnrolmentID)
             .OnDelete(DeleteBehavior.Cascade);
            r.ToTable(t =>
            {
                t.HasCheckConstraint("CK_Results_Position", "[Position] IS NULL OR [Position] > 0");
                t.HasCheckConstraint("CK_Results_Status", "[Status] IN ('Finished','DNF','DSQ')");
            });
        });

        SeedData.Seed(modelBuilder);
    }
}
