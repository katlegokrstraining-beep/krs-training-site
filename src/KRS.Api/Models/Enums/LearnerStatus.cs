namespace KRS.Api.Models.Enums;

/// <summary>
/// Current administrative status of a learner record.
/// </summary>
public enum LearnerStatus
{
    Applicant = 1,
    Active = 2,
    Completed = 3,
    Withdrawn = 4,
    Suspended = 5,
    Inactive = 6
}
