using Microsoft.EntityFrameworkCore;
using PoorMansHSM.Infrastructure.Data;

Console.WriteLine("PoorMansHSM Migrations Tool");
Console.WriteLine("============================");
Console.WriteLine();

// This is a stub console application for running migrations
// Use: dotnet ef migrations add <MigrationName> --project src/PoorMansHSM.Migrations
// Use: dotnet ef database update --project src/PoorMansHSM.Migrations

var factory = new HsmDbContextFactory();
var context = factory.CreateDbContext(args);

try
{
    Console.WriteLine("Checking database connectivity...");
    await context.Database.CanConnectAsync();
    Console.WriteLine("Database connection successful!");
    
    Console.WriteLine($"Database path: {context.Database.GetConnectionString()}");
}
catch (Exception ex)
{
    Console.WriteLine($"Error: {ex.Message}");
    return 1;
}

return 0;
