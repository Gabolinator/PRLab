using System.Threading.Channels;
using PRLab.ApiClient.Management;

namespace PRLab.Management.Web.Tests.Components.Pages.Equipment;

internal sealed class VisibilityClientProbe : IManagementVisibilityClient
{
    private readonly Channel<VisibilityRequest> requests = Channel.CreateUnbounded<VisibilityRequest>();

    public Task SetVisibilityAsync(EntityType entityType, Guid id, VisibilityPutDTO body, CancellationToken cancellationToken = default)
    {
        var request = new VisibilityRequest(entityType, id, body.VisibilityScope);
        requests.Writer.TryWrite(request);
        return request.Completion.Task.WaitAsync(cancellationToken);
    }

    public Task<VisibilityRequest> NextAsync() => requests.Reader.ReadAsync().AsTask().WaitAsync(TimeSpan.FromSeconds(5));

    public sealed record VisibilityRequest(EntityType EntityType, Guid Id, VisibilityScope Visibility)
    {
        public TaskCompletionSource Completion { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
    }
}
