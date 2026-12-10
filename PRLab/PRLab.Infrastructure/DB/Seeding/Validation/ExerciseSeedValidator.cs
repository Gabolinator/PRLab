using PRLab.Domain;
using PRLab.Domain.Model.Value.Identifier;
using PRLab.Domain.Policies;
using PRLab.Infrastructure.DB.Seeding.FromJson.Dtos.Exercise;

namespace PRLab.Infrastructure.DB.Seeding.Validation;

public static class ExerciseSeedValidator
{
    public static void Validate(ExerciseSeedJsonDto seedDto)
    {
        ArgumentNullException.ThrowIfNull(seedDto);

        AliasSeedValidator.Validate(seedDto.Name, seedDto.Aliases);

        var ownerUserId = seedDto.OwnerUserId.HasValue
            ? UserId.FromGuid(seedDto.OwnerUserId.Value)
            : (UserId?)null;

        try
        {
            DomainGuard.NotEmptyName(
                seedDto.Name,
                nameof(seedDto.Name));

            DomainGuard.ValidOptionalId(
                seedDto.Id,
                nameof(seedDto.Id));


            DataAccessPolicy.ValidateOwnership(
                seedDto.Origin,
                ownerUserId);

            DataAccessPolicy.ValidateVisibility(
                seedDto.Origin,
                seedDto.VisibilityScope);

            foreach (var step in seedDto.Steps)
            {
                try
                {
                    step.ExecutionDetails?.ToDomain();
                }
                catch (ArgumentException exception)
                {
                    throw new InvalidOperationException(
                        $"Step {step.Sequence} has invalid execution details: {exception.Message}", exception);
                }
            }
        }
        catch (Exception exception)
        {
            throw new InvalidOperationException(
                $"Exercise seed '{seedDto.Name}' is invalid: {exception.Message}",
                exception);
        }
    }
}
