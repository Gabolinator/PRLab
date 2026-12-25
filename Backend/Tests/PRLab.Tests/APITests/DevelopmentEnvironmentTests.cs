using FluentAssertions;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Hosting;
using PRLab.API.Modularity;
using PRLab.Application.Interface.UserService;
using PRLab.Common.Logging;
using PRLab.Infrastructure.Modularity;
using PRLab.Infrastructure.UserServices;

namespace PRLab.Tests.APITests;

public sealed class DevelopmentEnvironmentTests
{
    [Theory]
    [InlineData("Production")]
    [InlineData("Staging")]
    public void NonDevelopmentEnvironmentsDoNotRegisterDevelopmentUserServices(string environment)
    {
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions { EnvironmentName = environment });
        builder.ConfigureEnvironment(new PRLabLogger());
        builder.Services.AddUserServices(builder.Environment.IsDevelopment(), builder.Configuration);

        builder.Environment.EnvironmentName.Should().Be(environment);
        builder.Services.Should().NotContain(service => service.ServiceType == typeof(ICurrentUserService));
        builder.Services.Should().NotContain(service => service.ServiceType == typeof(DevelopmentUserInitializer));
    }
}
