using PRLab.Domain.Model.Value.Identifier;

namespace PRLab.Domain.Model.Entity;

public sealed partial record Movement
{
    private HashSet<MovementId> VariantIDs => Variants
        .Select(variant => variant.Id)
        .ToHashSet();

    public void MakeVariantOf(MovementId parentMovementId, User? changedBy = null)
    {
        DomainGuard.NotEmptyId(parentMovementId.Value, nameof(parentMovementId));
        if (parentMovementId == Id)
        {
            throw new ArgumentException("A movement cannot be a variant of itself.");
        }

        VariantOfId = parentMovementId;
        MarkUpdated(changedBy);
    }

    public void RemoveVariantParent(User? changedBy = null)
    {
        if (VariantOfId is null)
        {
            return;
        }

        VariantOfId = null;
        VariantOf = null;

        MarkUpdated(changedBy);
    }

    public void AddVariant(Movement variant, User? changedBy = null)
    {
        if (variant.Id == Id)
        {
            throw new ArgumentException("A movement cannot be a variant of itself.");
        }

        if (VariantIDs.Contains(variant.Id))
        {
            return;
        }

        variant.MakeVariantOf(Id, changedBy);

        variants.Add(variant);

        MarkUpdated(changedBy);
    }

    public void RemoveVariant(MovementId variantId, User? changedBy = null)
    {
        if (!VariantIDs.Contains(variantId))
        {
            return;
        }

        var variant = variants
            .FirstOrDefault(variant => variant.Id == variantId);

        if (variant is null)
        {
            return;
        }

        variant.RemoveVariantParent(changedBy);

        variants.Remove(variant);

        MarkUpdated(changedBy);
    }

    private bool ReplaceVariantOf(MovementId? variantOfId)
    {
        if (variantOfId == Id)
        {
            throw new ArgumentException("A movement cannot be a variant of itself.");
        }

        if (VariantOfId == variantOfId)
        {
            return false;
        }

        VariantOfId = variantOfId;
        VariantOf = null;

        return true;
    }

    private bool ReplaceVariants(
        IReadOnlyCollection<Movement> updatedVariants,
        User? changedBy = null)
    {
        if (updatedVariants.Any(variant => variant.Id == Id))
        {
            throw new ArgumentException("A movement cannot be a variant of itself.");
        }

        var updatedVariantIDs = updatedVariants
            .Select(variant => variant.Id)
            .ToHashSet();

        if (VariantIDs.SetEquals(updatedVariantIDs))
        {
            return false;
        }

        foreach (var variant in variants)
        {
            variant.RemoveVariantParent(changedBy);
        }

        variants.Clear();

        foreach (var updatedVariant in updatedVariants)
        {
            updatedVariant.MakeVariantOf(Id, changedBy);
            variants.Add(updatedVariant);
        }

        return true;
    }
}
