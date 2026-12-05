namespace CoachInterv.Application.Features.Voice.UpdateDiscoveryVoiceProgress;

public static class UpdateDiscoveryVoiceProgressRequestValidator
{
    private static readonly HashSet<string> ValidFields =
    [
        "professional_title",
        "current_role",
        "years_of_experience",
        "professional_summary",
        "target_role",
        "career_goals",
        "skills",
        "projects"
    ];

    private static readonly HashSet<string> AllowedNotApplicableFields =
    [
        "current_role",
        "projects"
    ];

    public static List<string> Validate(
        UpdateDiscoveryVoiceProgressRequest request)
    {
        var errors = new List<string>();

        if (request.CompletedFields is null ||
            request.MissingFields is null ||
            request.NotApplicableFields is null)
        {
            errors.Add("All discovery progress classifications are required.");
            return errors;
        }

        var completed = request.CompletedFields.ToHashSet();
        var missing = request.MissingFields.ToHashSet();
        var notApplicable = request.NotApplicableFields.ToHashSet();

        if (completed.Count != request.CompletedFields.Count)
            errors.Add("Duplicate completed fields are not allowed.");

        if (missing.Count != request.MissingFields.Count)
            errors.Add("Duplicate missing fields are not allowed.");

        if (notApplicable.Count != request.NotApplicableFields.Count)
            errors.Add("Duplicate not-applicable fields are not allowed.");

        if (completed.Overlaps(missing) ||
            completed.Overlaps(notApplicable) ||
            missing.Overlaps(notApplicable))
        {
            errors.Add("Discovery field classifications cannot overlap.");
        }

        var allFields = completed
            .Concat(missing)
            .Concat(notApplicable)
            .ToHashSet();

        if (!allFields.SetEquals(ValidFields))
            errors.Add("Every discovery information field must be classified exactly once.");

        if (!notApplicable.IsSubsetOf(AllowedNotApplicableFields))
        {
            errors.Add(
                "Only current_role and projects can be marked not applicable.");
        }

        return errors;
    }
}