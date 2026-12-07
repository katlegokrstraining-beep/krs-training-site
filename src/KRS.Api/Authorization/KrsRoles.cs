namespace KRS.Api.Authorization;

public static class KrsRoles
{
    public const string SystemAdministrator = "System Administrator";
    public const string TrainingCoordinator = "Training Coordinator";
    public const string Administrator = "Administrator";
    public const string Assessor = "Assessor";
    public const string Learner = "Learner";

    public static readonly string[] All =
    [
        SystemAdministrator,
        TrainingCoordinator,
        Administrator,
        Assessor,
        Learner
    ];
}
