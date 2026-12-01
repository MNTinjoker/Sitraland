using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.Extensions.Configuration;

namespace SitraLand_Api.Data;

/// <summary>
/// Creates the EF Core context without bootstrapping the web application.
/// </summary>
public sealed class DatabaseContextDesignTimeFactory : IDesignTimeDbContextFactory<DatabaseContext>
{
    public DatabaseContext CreateDbContext(string[] args)
    {
        // EF CLI may execute with either the repository root or project folder
        // as its working directory. Only select the nested path when the file
        // actually exists; otherwise SetBasePath must remain a valid directory.
        var basePath = Directory.GetCurrentDirectory();
        var nestedSettings = Path.Combine(basePath, "SitraLand_Api", "appsettings.json");
        if (!File.Exists(Path.Combine(basePath, "appsettings.json")) && File.Exists(nestedSettings))
        {
            basePath = Path.Combine(basePath, "SitraLand_Api");
        }

        var configuration = new ConfigurationBuilder()
            .SetBasePath(basePath)
            .AddJsonFile("appsettings.json", optional: true)
            .AddJsonFile("appsettings.Development.json", optional: true)
            .AddEnvironmentVariables()
            .Build();

        var connectionString = Environment.GetEnvironmentVariable("MIGRATION_CONNECTION")
            ?? configuration.GetConnectionString("sqlConnection");

        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException(
                "A SQL Server connection string must be provided through MIGRATION_CONNECTION or ConnectionStrings:sqlConnection.");
        }

        var options = new DbContextOptionsBuilder<DatabaseContext>()
            .UseSqlServer(connectionString)
            .Options;

        return new DatabaseContext(options);
    }
}
