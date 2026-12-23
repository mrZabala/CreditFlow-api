using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace CreditFlow.DataAccess
{
    public sealed class CreditFlowDbContextFactory : IDesignTimeDbContextFactory<CreditFlowDbContext>
    {
        public CreditFlowDbContext CreateDbContext(string[] args)
        {
            var connectionString = Environment.GetEnvironmentVariable("CREDITFLOW_CONNECTION_STRING")
                ?? "Server=(localdb)\\MSSQLLocalDB;Database=CreditFlow;Trusted_Connection=True;TrustServerCertificate=True;MultipleActiveResultSets=True";

            var optionsBuilder = new DbContextOptionsBuilder<CreditFlowDbContext>();
            optionsBuilder.UseSqlServer(connectionString);
            return new CreditFlowDbContext(optionsBuilder.Options);
        }
    }
}
