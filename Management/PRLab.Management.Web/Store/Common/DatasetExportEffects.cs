using Fluxor;
using PRLab.ApiClient.Management;
using PRLab.Common.Logging;
using PRLab.Management.Web.Common.ErrorHandling;
using PRLab.Management.Web.Models.ErrorHandling;

namespace PRLab.Management.Web.Store.Common;

public sealed record LoadExportFormats(Guid RequestId, CancellationToken Token);
public sealed record ExportFormatsLoaded(Guid RequestId, IReadOnlyCollection<ExportFormatCapability> Formats);
public sealed record DatasetExportRequested(Guid RequestId, DatasetExportDTO Request, bool Preview, CancellationToken Token);
public sealed record DatasetCountLoaded(Guid RequestId, int Count);
public sealed record DatasetExportFailureAction(Guid RequestId, ApiErrorResult Error);

public sealed class DatasetExportEffects(IManagementExportsClient client, IAppLogger logger)
{
    [EffectMethod]
    public Task LoadFormatsAsync(LoadExportFormats action, IDispatcher dispatcher) =>
        new EffectRequestExecutor(logger, nameof(DatasetExportEffects)).ExecuteAsync(
            action.Token,
            async ct => await client.GetExportFormatsAsync(ct),
            formats => dispatcher.Dispatch(new ExportFormatsLoaded(action.RequestId, formats.ToArray())),
            exception => Fail(action.RequestId, exception, "Unable to load export formats. Try again.", dispatcher));

    [EffectMethod]
    public Task ExportAsync(DatasetExportRequested action, IDispatcher dispatcher) =>
        new EffectRequestExecutor(logger, nameof(DatasetExportEffects)).ExecuteAsync(
            action.Token,
            async ct =>
            {
                if (action.Preview)
                {
                    var count = await client.CountDatasetAsync(action.Request, ct);
                    return (object)new DatasetCountLoaded(action.RequestId, count.Count);
                }

                using var response = await client.ExportDatasetAsync(action.Request, ct);
                using var buffer = new MemoryStream();
                await response.Stream.CopyToAsync(buffer, ct);
                return new ExportFileSuccessAction(action.RequestId, buffer.ToArray());
            },
            dispatcher.Dispatch,
            exception => Fail(action.RequestId, exception,
                action.Preview ? "Unable to count matching records. Try again." : "Unable to export dataset. Try again.",
                dispatcher));

    private static void Fail(Guid requestId, Exception exception, string message, IDispatcher dispatcher) =>
        dispatcher.Dispatch(new DatasetExportFailureAction(requestId, ApiErrorHandler.Handle(exception, new ApiErrorContext
        {
            UnexpectedFailureMessage = message
        })));
}
