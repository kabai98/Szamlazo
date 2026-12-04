using Microsoft.AspNetCore.Identity;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Szamlazo.Application.Contracts;
using Szamlazo.Infrastructure.Identity;
using Szamlazo.Infrastructure.Importing;
using Szamlazo.Infrastructure.Persistence;
using Szamlazo.Infrastructure.Persistence.Households;
using Szamlazo.Infrastructure.Documents;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Szamlazo.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, string storage)
    {
        var connectionString = new SqliteConnectionStringBuilder { DataSource = Path.Combine(storage, "ledger.db") }.ToString();
        services.AddDbContext<LedgerDb>(options => options.UseSqlite(connectionString));
        services.TryAddSingleton<TimeProvider>(TimeProvider.System);
        services.AddSingleton(new PrivateOriginalFiles(storage));
        services.AddScoped<DocumentAttachmentRules>();
        services.AddScoped<IOriginalUploadStore, EfOriginalUploadStore>();
        services.AddScoped<ILedgerStore, EfLedgerStore>();
        services.AddScoped<IAccountSettingsStore, EfAccountSettingsStore>();
        services.AddScoped<IHouseholdStore, EfHouseholdStore>();
        services.AddScoped<IHouseholdLedgerStore, EfHouseholdLedgerStore>();
        services.AddSingleton<ExternalToolRunner>();
        services.AddSingleton<ImageOcrService>();
        services.AddSingleton<PdfTextReader>();
        services.AddSingleton<IDocumentReader, DocumentReader>();
        services.AddIdentity<Account, IdentityRole>(options =>
        {
            options.User.RequireUniqueEmail = true;
            options.Password.RequiredLength = 10;
            options.Password.RequireNonAlphanumeric = false;
            options.Password.RequireUppercase = false;
            options.Password.RequireLowercase = false;
            options.Password.RequireDigit = false;
        }).AddEntityFrameworkStores<LedgerDb>();
        return services;
    }
}
