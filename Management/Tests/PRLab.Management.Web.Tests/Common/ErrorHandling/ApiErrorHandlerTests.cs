using System.Collections.Immutable;
using FluentAssertions;
using PRLab.ApiClient.Management;
using PRLab.Management.Web.Common.ErrorHandling;
using PRLab.Management.Web.Common.Localization;
using PRLab.Management.Web.Models.ErrorHandling;

namespace PRLab.Management.Web.Tests.Common.ErrorHandling;

public sealed class ApiErrorHandlerTests
{
    private static readonly IReadOnlyDictionary<string, IEnumerable<string>> Headers = new Dictionary<string, IEnumerable<string>>();

    [Theory]
    [InlineData(400)]
    [InlineData(422)]
    public void Handle_ValidationProblem_ShouldPreserveOriginalFieldKeysMessagesAndStatus(int statusCode)
    {
        var messages = new List<string> { " First error. ", "Second error." };
        var errors = new Dictionary<string, ICollection<string>>
        {
            ["Descriptor.Content"] = messages,
            ["Aliases[0]"] = new List<string> { "Alias rejected." }
        };
        var exception = ValidationException(statusCode, new ValidationProblemDetails
        {
            Detail = "Please correct these values.",
            Errors = errors
        });
        var context = new ApiErrorContext { ValidationFailedMessage = "Context validation message." };

        var result = ApiErrorHandler.Handle(exception, context);

        result.Message.Should().Be("Please correct these values.");
        result.StatusCode.Should().Be(statusCode);
        result.ValidationErrors.Keys.Should().BeEquivalentTo(["Descriptor.Content", "Aliases[0]"]);
        result.ValidationErrors["Descriptor.Content"].Should().Equal(" First error. ", "Second error.");
        result.ValidationErrors["Aliases[0]"].Should().Equal("Alias rejected.");
        messages.Clear();
        errors.Clear();
        result.ValidationErrors["Descriptor.Content"].Should().Equal(" First error. ", "Second error.");
        result.ValidationErrors.Should().HaveCount(2);

        var changed = result.ValidationErrors.Add("New", ["Another error."]);
        changed.Should().HaveCount(3);
        result.ValidationErrors.Should().NotContainKey("New");
        var extendedMessages = result.ValidationErrors["Descriptor.Content"].Add("Third error.");
        extendedMessages.Should().HaveCount(3);
        result.ValidationErrors["Descriptor.Content"].Should().HaveCount(2);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    public void Handle_ValidationProblemWithoutDetailOrErrors_ShouldUseConfiguredValidationMessage(string? detail)
    {
        var result = ApiErrorHandler.Handle(ValidationException(400, new ValidationProblemDetails { Detail = detail }),
            new ApiErrorContext { ValidationFailedMessage = "Correct the equipment fields." });

        result.Message.Should().Be("Correct the equipment fields.");
        result.ValidationErrors.Should().BeSameAs(ImmutableDictionary<string, ImmutableArray<string>>.Empty);
        result.StatusCode.Should().Be(400);
    }

    [Theory]
    [InlineData(400)]
    [InlineData(422)]
    public void Handle_ProblemDetailsForValidation_ShouldUseStructuredDetailBeforeFallback(int statusCode)
    {
        var context = new ApiErrorContext { ValidationFailedMessage = "Context validation." };
        var detailed = ApiErrorHandler.Handle(ProblemException(statusCode, new ProblemDetails { Detail = "Specific validation detail." }), context);
        detailed.Message.Should().Be("Specific validation detail.");
        detailed.ValidationErrors.Should().BeEmpty();

        var missing = ApiErrorHandler.Handle(ProblemException(statusCode, null), context);
        missing.Message.Should().Be("Context validation.");
        missing.StatusCode.Should().Be(statusCode);

        ApiErrorHandler.Handle(ValidationException(statusCode, null)).Message.Should().Be(ManagementLabels.Messages.InvalidRequest);
        ApiErrorHandler.Handle(ProblemException(statusCode, new ProblemDetails { Detail = "   " })).Message.Should().Be(ManagementLabels.Messages.InvalidRequest);
    }

    [Theory]
    [InlineData(400, ManagementLabels.Messages.InvalidRequest)]
    [InlineData(401, ManagementLabels.Messages.AuthenticationRequired)]
    [InlineData(403, ManagementLabels.Messages.AuthorizationFailed)]
    [InlineData(404, ManagementLabels.Messages.ResourceNotFound)]
    [InlineData(409, ManagementLabels.Messages.Conflict)]
    [InlineData(422, ManagementLabels.Messages.InvalidRequest)]
    [InlineData(429, ManagementLabels.Messages.TooManyRequests)]
    [InlineData(500, ManagementLabels.Messages.OperationFailed)]
    [InlineData(503, ManagementLabels.Messages.OperationFailed)]
    [InlineData(418, ManagementLabels.Messages.OperationFailed)]
    public void Handle_ApiExceptionWithoutStructuredPayload_ShouldUseCentralizedStatusMessage(int statusCode, string expected)
    {
        var result = ApiErrorHandler.Handle(new ApiException("Private exception message", statusCode, "Private response body", Headers, null));

        result.Message.Should().Be(expected);
        result.StatusCode.Should().Be(statusCode);
        result.ValidationErrors.Should().BeEmpty();
    }

    [Theory]
    [InlineData(400, "Validation override")]
    [InlineData(401, "Authentication override")]
    [InlineData(403, "Authorization override")]
    [InlineData(404, "Not found override")]
    [InlineData(409, "Conflict override")]
    [InlineData(422, "Validation override")]
    [InlineData(429, ManagementLabels.Messages.TooManyRequests)]
    [InlineData(500, "Operation override")]
    [InlineData(502, "Operation override")]
    public void Handle_ConfiguredContext_ShouldOverrideApplicableStatusMessage(int statusCode, string expected)
    {
        var context = new ApiErrorContext
        {
            ValidationFailedMessage = "Validation override",
            AuthenticationRequiredMessage = "Authentication override",
            AuthorizationFailedMessage = "Authorization override",
            NotFoundMessage = "Not found override",
            ConflictMessage = "Conflict override",
            UnexpectedFailureMessage = "Operation override"
        };

        var result = ApiErrorHandler.Handle(ProblemException(statusCode, new ProblemDetails()), context);

        result.Message.Should().Be(expected);
        result.StatusCode.Should().Be(statusCode);
    }

    [Fact]
    public void Handle_WhitespaceOverride_ShouldUseStatusDefault()
    {
        var result = ApiErrorHandler.Handle(ProblemException(404, null), new ApiErrorContext { NotFoundMessage = "  " });
        result.Message.Should().Be(ManagementLabels.Messages.ResourceNotFound);
        result.ValidationErrors.Should().BeEmpty();
    }

    [Theory]
    [InlineData(401, ManagementLabels.Messages.AuthenticationRequired)]
    [InlineData(403, ManagementLabels.Messages.AuthorizationFailed)]
    [InlineData(404, ManagementLabels.Messages.ResourceNotFound)]
    [InlineData(409, ManagementLabels.Messages.Conflict)]
    [InlineData(429, ManagementLabels.Messages.TooManyRequests)]
    [InlineData(500, ManagementLabels.Messages.OperationFailed)]
    [InlineData(503, ManagementLabels.Messages.OperationFailed)]
    public void Handle_NonValidationProblem_ShouldNotExposeInternalDetails(int statusCode, string expected)
    {
        var result = ApiErrorHandler.Handle(ProblemException(statusCode, new ProblemDetails
        {
            Title = "Internal title",
            Detail = "Internal database details.",
            Status = 400
        }));

        result.Message.Should().Be(expected);
        result.StatusCode.Should().Be(statusCode);
        result.ValidationErrors.Should().BeEmpty();
        result.ToString().Should().NotContain("Internal").And.NotContain("Private");
    }

    [Fact]
    public void Handle_ServerFailureWithValidationPayload_ShouldIgnoreInternalPayload()
    {
        var result = ApiErrorHandler.Handle(ValidationException(500, new ValidationProblemDetails
        {
            Detail = "Internal failure.",
            Errors = new Dictionary<string, ICollection<string>> { ["Internal"] = new[] { "Sensitive details." } }
        }));

        result.Message.Should().Be(ManagementLabels.Messages.OperationFailed);
        result.ValidationErrors.Should().BeEmpty();
        result.StatusCode.Should().Be(500);
    }

    [Fact]
    public void Handle_ValidationStatusWithServerErrorPayload_ShouldUseHttpStatusAndIgnoreContradictoryPayload()
    {
        var result = ApiErrorHandler.Handle(ValidationException(400, new ValidationProblemDetails
        {
            Status = 500,
            Detail = "Internal failure.",
            Errors = new Dictionary<string, ICollection<string>> { ["Internal"] = new[] { "Sensitive details." } }
        }));

        result.Message.Should().Be(ManagementLabels.Messages.InvalidRequest);
        result.ValidationErrors.Should().BeEmpty();
        result.StatusCode.Should().Be(400);
    }

    [Fact]
    public void Handle_UnexpectedException_ShouldUseOperationFallbackWithoutTechnicalInformation()
    {
        var exception = new InvalidOperationException("HTTP 404 - private database information");
        var result = ApiErrorHandler.Handle(exception, new ApiErrorContext { UnexpectedFailureMessage = "Unable to save equipment." });
        result.Message.Should().Be("Unable to save equipment.");
        result.StatusCode.Should().BeNull();
        result.ValidationErrors.Should().BeEmpty();
        ApiErrorHandler.Handle(exception).Message.Should().Be(ManagementLabels.Messages.OperationFailed);
    }

    [Fact]
    public void Handle_EmptyValidationCollections_ShouldUseImmutableEmptyDictionary()
    {
        var result = ApiErrorHandler.Handle(ValidationException(400, new ValidationProblemDetails { Errors = new Dictionary<string, ICollection<string>>() }));
        result.ValidationErrors.Should().BeSameAs(ImmutableDictionary<string, ImmutableArray<string>>.Empty);
        new ApiErrorResult("Failure").ValidationErrors.Should().BeSameAs(ImmutableDictionary<string, ImmutableArray<string>>.Empty);
    }

    private static ApiException<ProblemDetails> ProblemException(int status, ProblemDetails? details) =>
        new("Private exception message", status, "Private response body", Headers, details!, null);

    private static ApiException<ValidationProblemDetails> ValidationException(int status, ValidationProblemDetails? details) =>
        new("Private exception message", status, "Private response body", Headers, details!, null);
}
