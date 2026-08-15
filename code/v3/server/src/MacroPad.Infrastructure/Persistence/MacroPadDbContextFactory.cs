using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace MacroPad.Infrastructure.Persistence;

public sealed class MacroPadDbContextFactory : IDesignTimeDbContextFactory<MacroPadDbContext>
{
    public MacroPadDbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<MacroPadDbContext>()
            .UseSqlite("Data Source=macropad-design.db")
            .Options;
        return new MacroPadDbContext(options);
    }
}
