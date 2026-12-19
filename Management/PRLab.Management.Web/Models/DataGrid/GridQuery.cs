using MudBlazor;

namespace PRLab.Management.Web.Models.DataGrid;

public sealed record GridQuery<T>(GridState<T> State, string? SearchText, IReadOnlyList<string> SearchFields);
