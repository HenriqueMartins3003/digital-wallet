using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Wallet.Application.Accounts;
using Wallet.Application.Deposits;
using Wallet.Application.Transfers;

namespace Wallet.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.TryAddSingleton(TimeProvider.System);

        services.AddScoped<OpenAccountHandler>();
        services.AddScoped<GetAccountHandler>();
        services.AddScoped<DepositHandler>();
        services.AddScoped<TransferHandler>();

        return services;
    }
}
