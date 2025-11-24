using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace PoorMansHSM.Infrastructure.Data;

public class HsmDbContextFactory : IDesignTimeDbContextFactory<HsmDbContext>
{
    public HsmDbContext CreateDbContext(string[] args)
    {
        var optionsBuilder = new DbContextOptionsBuilder<HsmDbContext>();
        
        // Use a default SQLite database for design-time operations
        var dbPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "hsm.db");
        optionsBuilder.UseSqlite($"Data Source={dbPath}");

        return new HsmDbContext(optionsBuilder.Options);
    }
}
