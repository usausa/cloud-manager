namespace CloudManager.Components;

using Amazon;

using CloudManager.Host.Components.Pages;
using CloudManager.Host.Infrastructure.Aws;
using CloudManager.Host.Settings;
using CloudManager.Infrastructure.Aws;
using CloudManager.Services.Aws;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

public sealed class HomeTests : MudBlazorTestBase
{
    private readonly string profileFile = Path.GetTempFileName();

    public HomeTests()
    {
        File.WriteAllText(profileFile, "[test]\naws_access_key_id = test\naws_secret_access_key = test\n");
        AWSConfigs.AWSProfilesLocation = profileFile;
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);

        if (disposing)
        {
            AWSConfigs.AWSProfilesLocation = null;
            File.Delete(profileFile);
        }
    }

    [Fact]
    public void EachCardReportsItsOwnFailure()
    {
        // Arrange
        var factory = new AwsClientFactory(static () => throw new InvalidOperationException("denied"));
        Services.AddSingleton(new AwsSession(NullLogger<AwsSession>.Instance, new AwsSetting { DefaultProfile = "test" }));
        Services.AddSingleton(new Ec2Service(factory));
        Services.AddSingleton(new RdsService(factory));
        Services.AddSingleton(new CloudWatchService(factory));
        Services.AddSingleton(new EcsService(factory));

        // Act
        var cut = Render<Home>();

        // Assert
        foreach (var service in new[] { "EC2", "RDS", "CloudWatch", "ECS" })
        {
            Assert.Contains($"{service}: 取得失敗 (denied)", cut.Markup, StringComparison.Ordinal);
        }
    }
}
