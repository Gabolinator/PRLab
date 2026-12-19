using System.Threading.Channels;
using Bunit;
using FluentAssertions;
using Fluxor;
using Microsoft.Extensions.DependencyInjection;
using MudBlazor;
using MudBlazor.Services;
using PRLab.ApiClient.Management;
using PRLab.Common.Logging;
using PRLab.Management.Web.Components.Common;
using PRLab.Management.Web.Components.Pages.Equipment;
using PRLab.Management.Web.Modularity;
using PRLab.Management.Web.Store.Equipment;

namespace PRLab.Management.Web.Tests.Components.Pages.Equipment;

public sealed class EquipmentPageTests : BunitContext, IAsyncLifetime
{
    private readonly EquipmentClientProbe client = new();

    public EquipmentPageTests()
    {
        Services.AddMudServices();
        Services.AddManagementStore();
        Services.AddSingleton<IManagementEquipmentClient>(client);
        Services.AddSingleton<IAppLogger>(new PRLabLogger("Equipment page tests"));
        JSInterop.Mode = JSRuntimeMode.Loose;
    }

    Task IAsyncLifetime.InitializeAsync() => Task.CompletedTask;

    Task IAsyncLifetime.DisposeAsync() => DisposeAsync().AsTask();

    [Fact]
    public async Task Render_WhenEquipmentLoads_ShouldDisplayGeneratedDtoColumnsAndRefreshOnly()
    {
        var cut = await RenderPageAsync();
        var request = await client.NextAsync();
        var equipment = CreateEquipment("Barbell");

        cut.Markup.Should().Contain("Loading equipment");
        request.Completion.SetResult([equipment]);

        cut.WaitForAssertion(() => cut.Find("tbody").TextContent.Should().Contain("Barbell")
            .And.Contain("Public").And.Contain("A description").And.Contain("Alias A, Alias B"));
        cut.FindComponent<PRLabDataGrid<EquipmentGetDTO>>().Instance.Items.Should().ContainSingle().Which.Should().BeSameAs(equipment);
        cut.FindAll("button").Should().NotContain(button => button.TextContent.Trim() == "Create");
        cut.FindAll("button[aria-label='View'], button[aria-label='Edit'], button[aria-label='Delete']").Should().BeEmpty();
    }

    [Fact]
    public async Task Refresh_WhenRequestFails_ShouldPreserveCollectionAndShowSafeError()
    {
        var cut = await RenderPageAsync();
        (await client.NextAsync()).Completion.SetResult([CreateEquipment("Barbell")]);
        cut.WaitForAssertion(() => cut.Find("tbody").TextContent.Should().Contain("Barbell"));

        var refresh = cut.FindAll("button").Single(button => button.TextContent.Trim() == "Refresh").ClickAsync();
        var request = await client.NextAsync();
        cut.Find("tbody").TextContent.Should().Contain("Barbell");
        request.Completion.SetException(new InvalidOperationException("Internal test exception."));
        await refresh;

        cut.WaitForAssertion(() => cut.Markup.Should().Contain("Unable to load equipment from the Management API."));
        cut.Find("tbody").TextContent.Should().Contain("Barbell");
        cut.Markup.Should().NotContain("Internal test exception.");
    }

    [Fact]
    public async Task Render_WhenCollectionIsEmpty_ShouldShowEquipmentEmptyState()
    {
        var cut = await RenderPageAsync();

        (await client.NextAsync()).Completion.SetResult([]);

        cut.WaitForAssertion(() => cut.Markup.Should().Contain("No equipment found."));
        Services.GetRequiredService<IState<EquipmentState>>().Value.EquipmentLoadingState.IsLoaded.Should().BeTrue();
    }

    [Fact]
    public async Task Dispatch_WhenEquipmentIsAlreadyLoading_ShouldIgnoreOverlappingRequests()
    {
        var cut = await RenderPageAsync();
        var request = await client.NextAsync();
        var dispatcher = Services.GetRequiredService<IDispatcher>();

        await cut.InvokeAsync(() => dispatcher.Dispatch(new LoadEquipmentAction()));
        request.Completion.SetResult([CreateEquipment("Barbell")]);

        cut.WaitForAssertion(() => cut.Find("tbody").TextContent.Should().Contain("Barbell"));
        client.RequestCount.Should().Be(1);
    }

    [Fact]
    public async Task Dispatch_WhenTheSameLoadActionIsReplayed_ShouldExecuteEquipmentEffectOnlyOnce()
    {
        await Services.GetRequiredService<IStore>().InitializeAsync();
        var dispatcher = Services.GetRequiredService<IDispatcher>();
        var action = new LoadEquipmentAction();
        dispatcher.Dispatch(action);
        var request = await client.NextAsync();

        dispatcher.Dispatch(action);
        var cut = await RenderPageAsync();
        request.Completion.SetResult([CreateEquipment("Barbell")]);
        cut.WaitForAssertion(() => cut.Find("tbody").TextContent.Should().Contain("Barbell"));
        dispatcher.Dispatch(action);

        client.RequestCount.Should().Be(1);
    }

    [Fact]
    public async Task Render_WhenEquipmentIsCached_ShouldReuseStoreOnReturnToPage()
    {
        var cut = await RenderPageAsync();
        (await client.NextAsync()).Completion.SetResult([CreateEquipment("Barbell")]);
        cut.WaitForAssertion(() => cut.Find("tbody").TextContent.Should().Contain("Barbell"));
        await DisposeComponentsAsync();
        Render<MudPopoverProvider>();

        var returned = Render<EquipmentPage>();

        returned.Find("tbody").TextContent.Should().Contain("Barbell");
        client.RequestCount.Should().Be(1);
    }

    private static EquipmentGetDTO CreateEquipment(string name) => new()
    {
        Id = Guid.NewGuid(),
        Name = name,
        Visibility = VisibilityScope.Public,
        Descriptor = new DescriptionGetDTO { Content = "A description" },
        Aliases = ["Alias A", "Alias B"]
    };

    private async Task<IRenderedComponent<EquipmentPage>> RenderPageAsync()
    {
        await Services.GetRequiredService<IStore>().InitializeAsync();
        Render<MudPopoverProvider>();
        return Render<EquipmentPage>();
    }

    private sealed class EquipmentClientProbe : IManagementEquipmentClient
    {
        private readonly Channel<EquipmentRequest> requests = Channel.CreateUnbounded<EquipmentRequest>();
        private int requestCount;

        public int RequestCount => Volatile.Read(ref requestCount);

        public Task<ICollection<EquipmentGetDTO>> GetAllEquipmentsAsync(CancellationToken cancellationToken = default)
        {
            var request = new EquipmentRequest();
            Interlocked.Increment(ref requestCount);
            requests.Writer.TryWrite(request);
            return request.Completion.Task.WaitAsync(cancellationToken);
        }

        public Task<EquipmentGetDTO> GetEquipmentAsync(Guid id, CancellationToken cancellationToken = default) => throw new NotSupportedException();

        public Task<EquipmentGetDTO> PutEquipmentAsync(Guid id, EquipmentPutDTO? body = null, CancellationToken cancellationToken = default) => throw new NotSupportedException();

        public Task<EquipmentGetDTO> PostEquipmentAsync(EquipmentPostDTO? body = null, CancellationToken cancellationToken = default) => throw new NotSupportedException();

        public Task<EquipmentRequest> NextAsync() => requests.Reader.ReadAsync().AsTask().WaitAsync(TimeSpan.FromSeconds(5));
    }

    private sealed class EquipmentRequest
    {
        public TaskCompletionSource<ICollection<EquipmentGetDTO>> Completion { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
    }
}
