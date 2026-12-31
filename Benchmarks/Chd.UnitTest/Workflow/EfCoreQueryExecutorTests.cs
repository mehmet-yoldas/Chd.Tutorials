using Chd.Workflow.Services;
using Microsoft.EntityFrameworkCore;

namespace Chd.UnitTest.Workflow;

public class EfCoreQueryExecutorTests
{
    private sealed class DummyDbContext : DbContext
    {
        public DummyDbContext(DbContextOptions<DummyDbContext> options) : base(options) { }
    }

    private static EfCoreQueryExecutor<DummyDbContext> CreateExecutor()
    {
        var options = new DbContextOptionsBuilder<DummyDbContext>().Options;
        return new EfCoreQueryExecutor<DummyDbContext>(new DummyDbContext(options));
    }

    [Theory]
    [InlineData("SELECT Id, Name FROM Users", "Npgsql.EntityFrameworkCore.PostgreSQL", "SELECT Id, Name FROM Users LIMIT 100")]
    [InlineData("SELECT Id, Name FROM Users;", "Npgsql.EntityFrameworkCore.PostgreSQL", "SELECT Id, Name FROM Users LIMIT 100;")]
    [InlineData("SELECT Id, Name FROM Users", "Microsoft.EntityFrameworkCore.SqlServer", "SELECT TOP 100 Id, Name FROM Users")]
    [InlineData("SELECT DISTINCT Id FROM Users", "Microsoft.EntityFrameworkCore.SqlServer", "SELECT DISTINCT TOP 100 Id FROM Users")]
    [InlineData("SELECT Id FROM Users LIMIT 10", "Npgsql.EntityFrameworkCore.PostgreSQL", "SELECT Id FROM Users LIMIT 10")]
    [InlineData("SELECT TOP 10 Id FROM Users", "Microsoft.EntityFrameworkCore.SqlServer", "SELECT TOP 10 Id FROM Users")]
    public void ApplyRowLimit_UsesProviderSpecificSyntax(string sql, string provider, string expected)
    {
        var actual = EfCoreQueryExecutor<DummyDbContext>.ApplyRowLimit(sql, 100, provider);
        Assert.Equal(expected, actual);
    }

    [Theory]
    [InlineData("SELECT Id, Name FROM Users", true)]
    [InlineData("SELECT Id FROM Users WHERE Name = 'a;b';", true)]
    [InlineData("SELECT 1; MERGE INTO Users USING ...", false)]
    [InlineData("SELECT 1; SELECT 2", false)]
    [InlineData("SELECT pg_read_file('/etc/passwd')", false)]
    [InlineData("SELECT 1 WAITFOR DELAY '0:0:5'", false)]
    [InlineData("/* comment */ DELETE FROM Users", false)]
    public void IsQuerySafe_BlocksMultiStatementAndDangerousKeywords(string sql, bool expected)
    {
        var executor = CreateExecutor();
        Assert.Equal(expected, executor.IsQuerySafe(sql));
    }
}
