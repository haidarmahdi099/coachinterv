namespace CoachInterv.Application.Features.CandidateProfiles.UpdateProfile;

public static class UpdateCandidateProfileRequestValidator
{
    public static List<string> Validate(
        UpdateCandidateProfileRequest request)
    {
        var errors = new List<string>();

        if (request.YearsOfExperience < 0)
        {
            errors.Add("Years of experience cannot be negative.");
        }

        if (request.YearsOfExperience > 80)
        {
            errors.Add("Years of experience cannot exceed 80.");
        }

        if (request.ProfessionalTitle?.Length > 150)
        {
            errors.Add("Professional title cannot exceed 150 characters.");
        }

        if (request.CurrentRole?.Length > 150)
        {
            errors.Add("Current role cannot exceed 150 characters.");
        }

        if (request.ProfessionalSummary?.Length > 2000)
        {
            errors.Add("Professional summary cannot exceed 2000 characters.");
        }

        if (request.TargetRole?.Length > 150)
        {
            errors.Add("Target role cannot exceed 150 characters.");
        }

        if (request.CareerGoals?.Length > 2000)
        {
            errors.Add("Career goals cannot exceed 2000 characters.");
        }

        if (request.Skills is not null)
        {
            foreach (var skill in request.Skills)
            {
                if (string.IsNullOrWhiteSpace(skill))
                {
                    errors.Add("Skill names cannot be empty.");
                    continue;
                }

                if (skill.Trim().Length > 150)
                {
                    errors.Add("Skill names cannot exceed 150 characters.");
                }
            }
        }

        if (request.Projects is not null)
        {
            foreach (var project in request.Projects)
            {
                if (project.Name?.Length > 150)
                {
                    errors.Add("Project names cannot exceed 150 characters.");
                }

                if (project.Description?.Length > 2000)
                {
                    errors.Add("Project descriptions cannot exceed 2000 characters.");
                }

                if (project.Technologies is null)
                {
                    errors.Add("Project technologies cannot be null.");
                    continue;
                }

                foreach (var technology in project.Technologies)
                {
                    if (string.IsNullOrWhiteSpace(technology))
                    {
                        errors.Add("Project technologies cannot contain empty values.");
                        continue;
                    }

                    if (technology.Trim().Length > 150)
                    {
                        errors.Add("Technology names cannot exceed 150 characters.");
                    }
                }
            }
        }

        return errors;
    }
}