using System.Security.Claims;
using KRS.Api.Data;
using Microsoft.EntityFrameworkCore;

namespace KRS.Api.Authorization;

public static class LearnerOwnership
{
    // Learner records are currently linked to Identity accounts by email address.
    // Require exactly one matching learner record; ambiguous email matches are denied.
    public static async Task<int?> FindCurrentLearnerIdAsync(
        ClaimsPrincipal principal,
        KrsDbContext context,
        CancellationToken cancellationToken = default)
    {
        var email = principal.FindFirstValue(ClaimTypes.Email);
        if (string.IsNullOrWhiteSpace(email))
            return null;

        var matchingIds = await context.Learners
            .AsNoTracking()
            .Where(learner => learner.EmailAddress != null &&
                learner.EmailAddress.ToLower() == email.ToLower())
            .Select(learner => learner.Id)
            .Take(2)
            .ToListAsync(cancellationToken);

        return matchingIds.Count == 1 ? matchingIds[0] : null;
    }

    public static async Task<bool> OwnsApplicationAsync(
        ClaimsPrincipal principal,
        KrsDbContext context,
        int applicationId,
        CancellationToken cancellationToken = default)
    {
        var learnerId = await FindCurrentLearnerIdAsync(
            principal, context, cancellationToken);

        return learnerId.HasValue && await context.LearnerApplications
            .AsNoTracking()
            .AnyAsync(application =>
                application.Id == applicationId &&
                application.LearnerId == learnerId.Value,
                cancellationToken);
    }
}
