using PRLab.Domain.Model.Value.Provenance;

namespace PRLab.Domain.Model.Interface;

public interface IImportable
{
    ImportProvenance? Provenance { get; }
}