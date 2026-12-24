using PRLab.Domain.Model.Value.Enum.System;

namespace PRLab.ImportExport.FromJson;

public interface ISeedJsonSource
{
    string ReadJson(EntityType entity);
}
