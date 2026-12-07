using KRS.Api.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace KRS.Api.Data;

/// <summary>
/// KRS-owned database context. Model classes and migrations in this project
/// are independent of the Thuto Ke Matla application.
/// </summary>
public class KrsDbContext : IdentityDbContext<IdentityUser, IdentityRole, string>
{
    public KrsDbContext(DbContextOptions<KrsDbContext> options)
        : base(options)
    {
    }

    public DbSet<Learner> Learners => Set<Learner>();
    public DbSet<CourseCategory> CourseCategories => Set<CourseCategory>();
    public DbSet<Course> Courses => Set<Course>();
    public DbSet<CourseModule> CourseModules => Set<CourseModule>();
    public DbSet<LearnerApplication> LearnerApplications => Set<LearnerApplication>();
    public DbSet<ApplicationDocument> ApplicationDocuments => Set<ApplicationDocument>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<Learner>(entity =>
        {
            entity.HasIndex(x => x.LearnerNumber).IsUnique();
            entity.HasIndex(x => x.IdentificationOrPassportNumber)
                .IsUnique()
                .HasFilter("[IdentificationOrPassportNumber] IS NOT NULL");
        });

        builder.Entity<CourseCategory>(entity =>
        {
            entity.HasIndex(x => x.Name).IsUnique();
        });

        builder.Entity<Course>(entity =>
        {
            entity.HasIndex(x => x.CourseCode).IsUnique();
            entity.Property(x => x.Price).HasPrecision(18, 2);
            entity.HasOne(x => x.Category)
                .WithMany(x => x.Courses)
                .HasForeignKey(x => x.CourseCategoryId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<CourseModule>(entity =>
        {
            entity.HasIndex(x => new { x.CourseId, x.ModuleCode }).IsUnique();
            entity.HasOne(x => x.Course)
                .WithMany(x => x.Modules)
                .HasForeignKey(x => x.CourseId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<LearnerApplication>(entity =>
        {
            entity.HasIndex(x => x.ApplicationNumber).IsUnique();
            entity.HasOne(x => x.Learner)
                .WithMany()
                .HasForeignKey(x => x.LearnerId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(x => x.Course)
                .WithMany()
                .HasForeignKey(x => x.CourseId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<ApplicationDocument>(entity =>
        {
            entity.HasOne(x => x.LearnerApplication)
                .WithMany(x => x.Documents)
                .HasForeignKey(x => x.LearnerApplicationId)
                .OnDelete(DeleteBehavior.Cascade);
        });
    }
}
