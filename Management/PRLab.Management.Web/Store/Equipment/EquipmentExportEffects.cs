using Fluxor;
using PRLab.ApiClient.Management;
using PRLab.Common.Logging;
using PRLab.Management.Web.Common.ErrorHandling;
using PRLab.Management.Web.Common.Localization;
using PRLab.Management.Web.Models.ErrorHandling;
using PRLab.Management.Web.Store.Common;

namespace PRLab.Management.Web.Store.Equipment;

public sealed record ExportEquipmentSeedAction(Guid RequestId, IReadOnlyCollection<Guid> EquipmentIds, CancellationToken CancellationToken);

public sealed class EquipmentExportEffects(IManagementEquipmentClient client, IAppLogger logger)
{
    [EffectMethod]
    public Task ExportAsync(ExportEquipmentSeedAction action, IDispatcher dispatcher) =>
        new EffectRequestExecutor(logger, nameof(EquipmentExportEffects)).ExecuteAsync(
            action.CancellationToken,
            execute: async ct =>
            {
                using var response = await client.ExportEquipmentSeedAsync(
                    new EquipmentSeedExportDTO { EquipmentIds = action.EquipmentIds.ToArray() }, ct);
                using var buffer = new MemoryStream();
                await response.Stream.CopyToAsync(buffer, ct);
                return buffer.ToArray();
            },
            onSuccess: content => dispatcher.Dispatch(new ExportFileSuccessAction(action.RequestId, content)),
            onFailure: exception => dispatcher.Dispatch(new ExportFileFailureAction(action.RequestId,
                ApiErrorHandler.Handle(exception, new ApiErrorContext
                {
                    NotFoundMessage = ManagementLabels.Export.EquipmentUnavailable,
                    UnexpectedFailureMessage = ManagementLabels.Export.EquipmentFailed
                }))));
}
