namespace PRLab.Management.Web.Models.DataGrid;

public sealed record GridSearchField<T>(string Key, Func<T, IEnumerable<string?>>? ValuesSelector = null);
