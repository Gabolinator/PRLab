using System.ComponentModel.DataAnnotations;
using Bunit;
using FluentAssertions;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.AspNetCore.Components;
using MudBlazor.Services;
using PRLab.Management.Web.Components.Common;
using PRLab.Management.Web.Store.Common;

namespace PRLab.Management.Web.Tests.Components.Common;

public sealed class PRLabEntityFormTests : BunitContext
{
    public PRLabEntityFormTests()
    {
        Services.AddMudServices();
        JSInterop.Mode = JSRuntimeMode.Loose;
    }

    [Fact]
    public async Task Submit_WhenValid_ShouldInvokeOnceAndDisplayConfiguredContent()
    {
        var context = new EditContext(new TestModel { Name = "Barbell" });
        var submissions = new List<EditContext>();
        var cut = Render<PRLabEntityForm>(parameters => parameters
            .Add(component => component.EditContext, context)
            .AddChildContent("Equipment fields")
            .Add(component => component.SubmitLabel, "Create")
            .Add(component => component.OnSubmit, submitted => submissions.Add(submitted)));

        cut.Markup.Should().Contain("Equipment fields");
        cut.Find("button[type='submit']").TextContent.Trim().Should().Be("Create");
        await cut.Find("form").SubmitAsync();
        submissions.Should().ContainSingle().Which.Should().BeSameAs(context);
    }

    [Fact]
    public async Task Cancel_WhenInvalid_ShouldNotValidateOrSubmit()
    {
        var context = new EditContext(new TestModel());
        var validationRequests = 0;
        var submissions = 0;
        var cancellations = 0;
        context.OnValidationRequested += (_, _) => validationRequests++;
        var cut = Render<PRLabEntityForm>(parameters => parameters
            .Add(component => component.EditContext, context)
            .AddChildContent("Fields")
            .Add(component => component.OnSubmit, _ => submissions++)
            .Add(component => component.OnCancel, () => cancellations++));

        await cut.Find("button[type='button']").ClickAsync();
        cancellations.Should().Be(1);
        validationRequests.Should().Be(0);
        submissions.Should().Be(0);
        await cut.Find("form").SubmitAsync();

        validationRequests.Should().Be(1);
        submissions.Should().Be(0);
        cut.Markup.Should().Contain("The Name field is required.");
    }

    [Fact]
    public async Task Render_WhenLoadingOrFailed_ShouldDisplayProgressOrErrorAndDisableActionsWhileLoading()
    {
        var context = new EditContext(new TestModel { Name = "Barbell" });
        var submissions = 0;
        var requestId = Guid.NewGuid();
        var cut = Render<PRLabEntityForm>(parameters => parameters
            .Add(component => component.EditContext, context)
            .AddChildContent("Fields")
            .Add(component => component.OnSubmit, _ => submissions++)
            .Add(component => component.LoadingState, LoadingState.Loading(requestId)));

        cut.FindAll("button").Should().OnlyContain(button => button.HasAttribute("disabled"));
        cut.Find(".mud-progress-linear").Should().NotBeNull();
        await cut.Find("form").SubmitAsync();
        submissions.Should().Be(0);

        cut.Render(parameters => parameters.Add(component => component.LoadingState, LoadingState.Failure(requestId, "Save failed.")));
        cut.Markup.Should().Contain("Save failed.");
        cut.FindAll("button").Should().OnlyContain(button => !button.HasAttribute("disabled"));
        cut.FindAll(".mud-progress-linear").Should().BeEmpty();
    }

    [Fact]
    public async Task Submit_WhenCallbackIsPending_ShouldPreventAnotherInvocationBeforeLoadingStateChanges()
    {
        var context = new EditContext(new TestModel { Name = "Barbell" });
        var started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var finish = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var submissions = 0;
        var cut = Render<PRLabEntityForm>(parameters => parameters
            .Add(component => component.EditContext, context)
            .AddChildContent("Fields")
            .Add(component => component.OnSubmit, async _ =>
            {
                submissions++;
                started.SetResult();
                await finish.Task;
            }));

        var first = cut.Find("form").SubmitAsync();
        await started.Task.WaitAsync(TimeSpan.FromSeconds(5));
        await cut.Find("form").SubmitAsync();
        submissions.Should().Be(1);
        finish.SetResult();
        await first;
        cut.Find("button[type='submit']").HasAttribute("disabled").Should().BeFalse();
    }

    private sealed class TestModel
    {
        [Required]
        public string Name { get; set; } = string.Empty;
    }
}
