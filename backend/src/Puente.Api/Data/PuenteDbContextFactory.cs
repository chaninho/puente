using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Puente.Api.Data;

public sealed class PuenteDbContextFactory : IDesignTimeDbContextFactory<PuenteDbContext>
{
    public PuenteDbContext CreateDbContext(string[] args)
    {
        var configuration = new ConfigurationBuilder()
            .SetBasePath(Directory.GetCurrentDirectory())
            .AddJsonFile("appsettings.json", optional: true)
            .AddJsonFile("appsettings.Development.json", optional: true)
            .AddUserSecrets<PuenteDbContextFactory>(optional: true)
            .AddEnvironmentVariables()
            .Build();

        var connectionString = configuration.GetConnectionString("Default");
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException(
                "Falta ConnectionStrings:Default. Configúrala en appsettings.Development.json o con la variable ConnectionStrings__Default.");
        }

        var options = new DbContextOptionsBuilder<PuenteDbContext>()
            .UseNpgsql(connectionString)
            .Options;

        return new PuenteDbContext(options);
    }
}
