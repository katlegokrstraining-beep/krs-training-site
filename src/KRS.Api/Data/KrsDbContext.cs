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

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        // KRS-specific entity mappings will be added here as the learner,
        // course, application and programme models are introduced.
    }
}
