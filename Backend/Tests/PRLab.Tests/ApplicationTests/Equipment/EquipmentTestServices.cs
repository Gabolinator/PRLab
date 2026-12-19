using Microsoft.Extensions.DependencyInjection;
using PRLab.Application.Interface.DB.Repositories.Entity;
using PRLab.Application.Interface.UserService;
using PRLab.Application.Modularity;
using PRLab.Domain.Model.Entity;
using PRLab.Domain.Model.Value.Identifier;

namespace PRLab.Tests.ApplicationTests.Equipment;

internal static class EquipmentTestServices
{
    public static ServiceProvider Create(IEquipmentRepository repository, ICurrentUserService? currentUser = null) =>
        new ServiceCollection()
            .AddSingleton(repository)
            .AddSingleton<ICurrentUserService>(currentUser ?? new CurrentUserProbe(null))
            .AddPRLabApplication()
            .BuildServiceProvider();
}

internal sealed class CurrentUserProbe(User? user) : ICurrentUserService
{
    public List<CancellationToken> Tokens { get; } = [];

    public bool IsAuthenticated => user is not null;

    public UserId GetRequiredUserId() => user?.Id ?? throw new InvalidOperationException("User required.");

    public Task<User?> GetCurrentUserAsync(CancellationToken ct = default)
    {
        Tokens.Add(ct);
        ct.ThrowIfCancellationRequested();
        return Task.FromResult(user);
    }

    public async Task<User> GetRequiredCurrentUserAsync(CancellationToken ct = default) =>
        await GetCurrentUserAsync(ct) ?? throw new InvalidOperationException("User required.");
}
