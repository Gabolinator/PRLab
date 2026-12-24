using PRLab.Management.Web.Models.ErrorHandling;

namespace PRLab.Management.Web.Store.Common;

public sealed record ExportFileSuccessAction(Guid RequestId, byte[] Content);
public sealed record ExportFileFailureAction(Guid RequestId, ApiErrorResult Error);
