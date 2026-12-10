using PRLab.Domain.Model.Interface;
using PRLab.Domain.Model.Join;
using PRLab.Domain.Model.Value;
using PRLab.Domain.Model.Value.Enum.Anatomy;
using PRLab.Domain.Model.Value.Identifier;
using PRLab.Domain.Model.Value.Update;
using PRLab.Domain.Utilities;

namespace PRLab.Domain.Model.Entity;

public sealed partial record Muscle : IAudited, IDescribed
{
    public MuscleId Id { get; init; }

    public string Name { get; private set; } = string.Empty;
    
    public string NameKey { get; private set; } = string.Empty;

    private readonly List<MuscleAlias> aliases = [];

    public IReadOnlyCollection<MuscleAlias> Aliases => aliases.AsReadOnly();

    public void AddAlias(string value) => AddAlias(Alias.New(value));

    public void AddAlias(Alias alias)
    {
        ArgumentNullException.ThrowIfNull(alias);
        if (aliases.Any(relation => relation.AliasValueKey == alias.ValueKey))
        {
            throw new InvalidOperationException($"Alias '{alias.Value}' already exists for '{Name}'.");
        }

        aliases.Add(MuscleAlias.New(Id, alias));
    }

    public bool RemoveAlias(string value)
    {
        var valueKey = Alias.GetValueKey(value);
        var relation = aliases.SingleOrDefault(link => link.AliasValueKey == valueKey);

        return relation is not null && aliases.Remove(relation);
    }

    public string? LatinName { get; private set; }

    public BodySection BodySection { get; private set; }
    
    private readonly List<MuscleFunctionAssignment> functions = [];

    public IReadOnlyCollection<MuscleFunctionAssignment> Functions => functions;

    public Description Description { get; private set; } = null!;

    public AuditInfo Audit { get; private set; } = null!;

    private readonly List<MuscleAntagonist> antagonists = [];

    public IReadOnlyCollection<MuscleAntagonist> Antagonists => antagonists;

    private Muscle()
    {
        // EF Core
    }

    private Muscle(
        MuscleId id,
        string name,
        string? latinName,
        BodySection bodySection,
        Description description,
        AuditInfo audit)
    {
        // muscles are always built-in so no visibility scope - there always Public
        
        DomainGuard.NotEmptyId(
            id.Value,
            nameof(id));

        DomainGuard.NotEmptyName(
            name,
            nameof(name));
        
        ArgumentNullException.ThrowIfNull(description);
        ArgumentNullException.ThrowIfNull(audit);
        
        Id = id;
        SetName(name);
        LatinName = NormalizeLatinName(latinName);
        BodySection = bodySection;
        Description = description;
        Audit = audit;
    }

    public static Muscle New(
        string name,
        string? latinName,
        BodySection bodySection,
        Description description,
        User? createdBy = null)
    {
        ArgumentNullException.ThrowIfNull(description);

        return new Muscle(
            MuscleId.New(),
            name,
            latinName,
            bodySection,
            description,
            AuditInfo.New(createdBy)
        );
    }

    public static Muscle New(
        string name,
        string? latinName,
        BodySection bodySection,
        string? description,
        User? createdBy = null)
    {
        return new Muscle(
            MuscleId.New(),
            name,
            latinName,
            bodySection,
            Description.New(description),
            AuditInfo.New(createdBy)
        );
    }

    public static Muscle NewWithId(
        MuscleId id,
        string name,
        string? latinName,
        BodySection bodySection,
        Description description,
        User? createdBy = null)
    {
        if (id.Value == Guid.Empty)
        {
            throw new ArgumentException("Muscle id cannot be empty.", nameof(id));
        }

        ArgumentNullException.ThrowIfNull(description);

        return new Muscle(
            id,
            name,
            latinName,
            bodySection,
            description,
            AuditInfo.New(createdBy)
        );
    }
    
    public bool Update(MuscleUpdate update)
    {
        ArgumentNullException.ThrowIfNull(update);

        var hasChanged = false;

        if (!string.IsNullOrWhiteSpace(update.Name))
        {
            SetName(update.Name);
            hasChanged = true;
        }

        if (update.LatinNameWasProvided)
        {
            LatinName = NormalizeLatinName(update.LatinName);
            hasChanged = true;
        }

        if (update.BodySection.HasValue)
        {
            BodySection = update.BodySection.Value;
            hasChanged = true;
        }

        if (update.DescriptionUpdate is not null)
        {
            Description = Description.ChangeContent(
                update.DescriptionUpdate.Content,
                update.DescriptionUpdate.Language
            );

            hasChanged = true;
        }

        if (hasChanged)
        {
            MarkUpdated(update.UpdatedBy);
        }

        return hasChanged;
    }
    
    private void SetName(string name)
    {
        Name = FormatingUtilities.NormalizeName(name);
        NameKey = FormatingUtilities.NormalizeNameKey(name);
    }

    public void ChangeBodySection(
        BodySection bodySection,
        User? changedBy = null)
    {
        BodySection = bodySection;
        MarkUpdated(changedBy);
    }

    public void Rename(
        string name,
        User? changedBy = null)
    {
        SetName(name);
        MarkUpdated(changedBy);
    }

    public void ChangeLatinName(
        string? latinName,
        User? changedBy = null)
    {
        LatinName = NormalizeLatinName(latinName);
        MarkUpdated(changedBy);
    }

    public void ChangeDescription(
        string? content,
        LocalizationHelper.Language? languageCode,
        User? changedBy = null)
    {
        Description = Description.ChangeContent(content, languageCode);
        MarkUpdated(changedBy);
    }

    public void RemoveDescription(
        LocalizationHelper.Language? languageCode,
        User? changedBy = null)
    {
        Description = Description.RemoveContent(languageCode);
        MarkUpdated(changedBy);
    }

    void IAudited.MarkUpdated(User? changedBy)
    {
        MarkUpdated(changedBy);
    }

    public void Delete(User? deletedBy = null)
    {
        if (Audit.IsDeleted)
        {
            return;
        }

        MarkDeleted(deletedBy);
    }
    
    public void Restore(User? restoredBy = null)
    {
        if (!Audit.IsDeleted)
        {
            return;
        }

        MarkRestored(restoredBy);
    }

    private void MarkRestored(User? restoredBy)
    {
        Audit = Audit.MarkRestored(restoredBy);
    }

    void IAudited.MarkDeleted(User? deletedBy)
    {
        MarkDeleted(deletedBy);
    }

    private static string? NormalizeLatinName(string? latinName)
    {
        if (string.IsNullOrWhiteSpace(latinName))
        {
            return null;
        }

        return latinName.Trim();
    }

    private void MarkUpdated(User? changedBy = null)
    {
        Audit = Audit.MarkUpdated(changedBy);
    }

    private void MarkDeleted(User? deletedBy = null)
    {
        Audit = Audit.MarkDeleted(deletedBy);
    }
}