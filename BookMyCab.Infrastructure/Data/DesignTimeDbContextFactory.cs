using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace BookMyCab.Infrastructure.Data;

public class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<BookMyCabDbContext>
{
    public BookMyCabDbContext CreateDbContext(string[] args)
    {
        var optionsBuilder = new DbContextOptionsBuilder<BookMyCabDbContext>();
        optionsBuilder.UseSqlServer(
            "Server=DEV;Database=BookMyCabDB;User Id=sa;Password=Admin@1234;TrustServerCertificate=True;MultipleActiveResultSets=True");
        return new BookMyCabDbContext(optionsBuilder.Options);
    }
}
