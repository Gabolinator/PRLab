using FluentAssertions;
using Fluxor;
using PRLab.ApiClient.Management;
using PRLab.Common.Logging;
using PRLab.Management.Web.Common.Localization;
using PRLab.Management.Web.Common.Navigation;
using PRLab.Management.Web.Store.Common;
using PRLab.Management.Web.Store.Equipment;

namespace PRLab.Management.Web.Tests.Store.Equipment;

public sealed class EquipmentEffectsTests
{
    private static readonly IReadOnlyDictionary<string, IEnumerable<string>> Headers = new Dictionary<string, IEnumerable<string>>();

    [Fact]
    public async Task LoadEquipment_WhenApiReturnsServerError_ShouldDispatchListFailureWithSafeContext()
    {
        var request = new LoadEquipmentAction();
        var state = new EquipmentState { ListLoadingState = LoadingState.Loading(request.RequestId) };
        var client = new ClientProbe(new ApiException<ProblemDetails>("Technical error", 503, "Private body", Headers,
            new ProblemDetails { Detail = "Database details" }, null));
        var (dispatcher, actions) = CaptureDispatcher();
        using var effects = CreateEffects(client, state);

        await effects.HandleLoadEquipmentAsync(request, dispatcher);

        var failure = actions.Should().ContainSingle().Which.Should().BeOfType<LoadEquipmentFailureAction>().Subject;
        failure.RequestId.Should().Be(request.RequestId);
        failure.Error.Message.Should().Be(ManagementPages.Equipment.LoadingFailedMessage);
        failure.Error.StatusCode.Should().Be(503);
        failure.Error.ValidationErrors.Should().BeEmpty();
    }

    [Fact]
    public async Task LoadDetails_WhenEquipmentNotFound_ShouldDispatchDetailsFailureWithEquipmentMessage()
    {
        var request = new LoadEquipmentDetailsAction(Guid.NewGuid());
        var state = new EquipmentState { DetailsLoadingState = LoadingState.Loading(request.RequestId) };
        var client = new ClientProbe(new ApiException("Technical error", 404, "Private body", Headers, null));
        var (dispatcher, actions) = CaptureDispatcher();
        using var effects = CreateEffects(client, state);

        await effects.HandleLoadEquipmentDetailsAsync(request, dispatcher);

        var failure = actions.Should().ContainSingle().Which.Should().BeOfType<LoadEquipmentDetailsFailureAction>().Subject;
        failure.RequestId.Should().Be(request.RequestId);
        failure.Error.Message.Should().Be("Equipment was not found.");
        failure.Error.StatusCode.Should().Be(404);
        failure.Error.ValidationErrors.Should().BeEmpty();
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Submit_WhenValidationFails_ShouldDispatchCorrelatedSubmissionFailureWithFieldErrors(bool update)
    {
        var requestId = Guid.NewGuid();
        var state = new EquipmentState { SubmissionLoadingState = LoadingState.Loading(requestId) };
        var fieldErrors = new Dictionary<string, ICollection<string>> { ["Aliases[0]"] = new[] { "Invalid alias.", "Another validation error." } };
        var client = new ClientProbe(new ApiException<ValidationProblemDetails>("Technical error", 422, "Private body", Headers,
            new ValidationProblemDetails { Errors = fieldErrors }, null));
        var (dispatcher, actions) = CaptureDispatcher();
        using var effects = CreateEffects(client, state);

        if (update)
        {
            await effects.HandleUpdateEquipmentAsync(new UpdateEquipmentAction(requestId, Guid.NewGuid(), new EquipmentPutDTO()), dispatcher);
        }
        else
        {
            await effects.HandleCreateEquipmentAsync(new CreateEquipmentAction(requestId, new EquipmentPostDTO()), dispatcher);
        }

        var failure = actions.Should().ContainSingle().Which.Should().BeOfType<EquipmentSubmissionFailureAction>().Subject;
        failure.RequestId.Should().Be(requestId);
        failure.Error.Message.Should().Be(ManagementLabels.Messages.ValidationFailed);
        failure.Error.StatusCode.Should().Be(422);
        failure.Error.ValidationErrors["Aliases[0]"].Should().Equal("Invalid alias.", "Another validation error.");
    }

    [Fact]
    public async Task Submit_WhenNameConflicts_ShouldUseTheOperationConflictMessage()
    {
        var requestId = Guid.NewGuid();
        var state = new EquipmentState { SubmissionLoadingState = LoadingState.Loading(requestId) };
        var client = new ClientProbe(new ApiException("Technical error", 409, "Private body", Headers, null));
        var (dispatcher, actions) = CaptureDispatcher();
        using var effects = CreateEffects(client, state);

        await effects.HandleCreateEquipmentAsync(new CreateEquipmentAction(requestId, new EquipmentPostDTO()), dispatcher);

        var failure = actions.Should().ContainSingle().Which.Should().BeOfType<EquipmentSubmissionFailureAction>().Subject;
        failure.Error.Message.Should().Be("An equipment with this name already exists.");
        failure.Error.StatusCode.Should().Be(409);
    }

    [Theory]
    [InlineData("List")]
    [InlineData("Details")]
    [InlineData("Create")]
    [InlineData("Update")]
    public async Task Operation_WhenDisposedDuringApiRequest_ShouldNotDispatchFailure(string operation)
    {
        var list = new LoadEquipmentAction();
        var details = new LoadEquipmentDetailsAction(Guid.NewGuid());
        var submissionId = Guid.NewGuid();
        var state = new EquipmentState
        {
            ListLoadingState = LoadingState.Loading(list.RequestId),
            DetailsLoadingState = LoadingState.Loading(details.RequestId),
            SubmissionLoadingState = LoadingState.Loading(submissionId)
        };
        var client = new ClientProbe();
        var (dispatcher, actions) = CaptureDispatcher();
        var effects = CreateEffects(client, state);

        var operationTask = operation switch
        {
            "List" => effects.HandleLoadEquipmentAsync(list, dispatcher),
            "Details" => effects.HandleLoadEquipmentDetailsAsync(details, dispatcher),
            "Create" => effects.HandleCreateEquipmentAsync(new CreateEquipmentAction(submissionId, new EquipmentPostDTO()), dispatcher),
            "Update" => effects.HandleUpdateEquipmentAsync(new UpdateEquipmentAction(submissionId, Guid.NewGuid(), new EquipmentPutDTO()), dispatcher),
            _ => throw new ArgumentOutOfRangeException(nameof(operation))
        };

        CancellationToken requestToken;
        try
        {
            requestToken = await client.Started.Task.WaitAsync(TimeSpan.FromSeconds(5));
        }
        finally
        {
            effects.Dispose();
        }

        await operationTask.WaitAsync(TimeSpan.FromSeconds(5));
        requestToken.IsCancellationRequested.Should().BeTrue();
        actions.Should().BeEmpty();
    }

    [Fact]
    public async Task Submit_WhenClientReportsFailureAfterCancellation_ShouldNotDispatchFailure()
    {
        var requestId = Guid.NewGuid();
        var state = new EquipmentState { SubmissionLoadingState = LoadingState.Loading(requestId) };
        var client = new ClientProbe(observeCancellation: false);
        var (dispatcher, actions) = CaptureDispatcher();
        var effects = CreateEffects(client, state);
        var submitting = effects.HandleCreateEquipmentAsync(new CreateEquipmentAction(requestId, new EquipmentPostDTO()), dispatcher);
        try
        {
            await client.Started.Task.WaitAsync(TimeSpan.FromSeconds(5));
        }
        finally
        {
            effects.Dispose();
            client.CompleteFailure(new ApiException("Late API failure", 500, null, Headers, null));
        }

        await submitting.WaitAsync(TimeSpan.FromSeconds(5));
        actions.Should().BeEmpty();
    }

    private static EquipmentEffects CreateEffects(ClientProbe client, EquipmentState state) =>
        new(client, new StateProbe(state), new PRLabLogger("Equipment effects tests"));

    private static (Dispatcher Dispatcher, List<object> Actions) CaptureDispatcher()
    {
        var actions = new List<object>();
        var dispatcher = new Dispatcher();
        dispatcher.ActionDispatched += (_, args) => actions.Add(args.Action);
        return (dispatcher, actions);
    }

    private sealed class StateProbe(EquipmentState state) : IState<EquipmentState>
    {
        public EquipmentState Value { get; } = state;

        public event EventHandler? StateChanged
        {
            add { }
            remove { }
        }
    }

    private sealed class ClientProbe : IManagementEquipmentClient
    {
        public Task<EquipmentImportPreviewResultDTO> PreviewEquipmentImportAsync(EquipmentImportPreviewDTO? body = null, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<EquipmentImportBatchResultDTO> ExecuteEquipmentImportAsync(EquipmentImportExecuteDTO? body = null, CancellationToken cancellationToken = default) => throw new NotSupportedException();

        public Task<FileResponse> ExportEquipmentSeedAsync(EquipmentSeedExportDTO? body = null, CancellationToken cancellationToken = default) => throw new NotSupportedException();

        public Task DeleteEquipmentAsync(Guid id, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        private readonly TaskCompletionSource<Exception> failure = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private readonly bool observeCancellation;

        public TaskCompletionSource<CancellationToken> Started { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public ClientProbe(Exception? exception = null, bool observeCancellation = true)
        {
            this.observeCancellation = observeCancellation;
            if (exception is not null)
            {
                failure.SetResult(exception);
            }
        }

        public void CompleteFailure(Exception exception) => failure.SetResult(exception);

        public Task<ICollection<EquipmentGetDTO>> GetAllEquipmentsAsync(CancellationToken cancellationToken = default) =>
            FailAsync<ICollection<EquipmentGetDTO>>(cancellationToken);

        public Task<EquipmentGetDTO> GetEquipmentAsync(Guid id, CancellationToken cancellationToken = default) =>
            FailAsync<EquipmentGetDTO>(cancellationToken);

        public Task<EquipmentGetDTO> PostEquipmentAsync(EquipmentPostDTO? body = null, CancellationToken cancellationToken = default) =>
            FailAsync<EquipmentGetDTO>(cancellationToken);

        public Task<EquipmentGetDTO> PutEquipmentAsync(Guid id, EquipmentPutDTO? body = null, CancellationToken cancellationToken = default) =>
            FailAsync<EquipmentGetDTO>(cancellationToken);

        private async Task<T> FailAsync<T>(CancellationToken cancellationToken)
        {
            Started.TrySetResult(cancellationToken);
            throw await (observeCancellation ? failure.Task.WaitAsync(cancellationToken) : failure.Task);
        }
    }
}
