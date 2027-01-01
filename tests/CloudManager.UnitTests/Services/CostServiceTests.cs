namespace CloudManager.Services;

using CloudManager.Infrastructure.Aws;
using CloudManager.Services.Aws;

public sealed class CostServiceTests
{
    [Theory]
    [InlineData("postgres", "PostgreSQL")]
    [InlineData("mysql", "MySQL")]
    [InlineData("mariadb", "MariaDB")]
    [InlineData("aurora-postgresql", "Aurora PostgreSQL")]
    [InlineData("aurora-mysql", "Aurora MySQL")]
    public void EngineMappingUsesRequestedEngine(string engine, string expected)
    {
        Assert.Equal(expected, CostService.GetDatabaseEngine(engine));
    }

    [Fact]
    public async Task UnknownEngineIsRejectedBeforeCreatingClient()
    {
        var service = new CostService(new AwsClientFactory(() => throw new InvalidOperationException("Client must not be created")));
        await Assert.ThrowsAsync<ArgumentException>(() => service.EstimateRdsAsync("unknown", "db.t3.medium", "ap-northeast-1", 730, TestContext.Current.CancellationToken).AsTask()).ConfigureAwait(true);
    }
}
