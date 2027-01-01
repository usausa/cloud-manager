namespace CloudManager.Components;

using CloudManager.Host.Components.Pages;
using CloudManager.Infrastructure.Aws;
using CloudManager.Models.Aws.Ecr;
using CloudManager.Services.Aws;

using Microsoft.Extensions.DependencyInjection;

public sealed class EcrImagesPageTests : MudBlazorTestBase
{
    [Fact]
    public void RenderShowsListFailure()
    {
        // Arrange
        Services.AddSingleton(new EcrService(new AwsClientFactory(static () => throw new InvalidOperationException("denied"))));

        // Act
        var cut = Render<EcrImagesPage>(static parameters => parameters.Add(static x => x.Repository, "repository"));

        // Assert
        Assert.Contains("denied", cut.Markup, StringComparison.Ordinal);
    }

    [Fact]
    public void DeleteMessageShowsAllTags()
    {
        var message = EcrImagesPage.GetDeleteMessage(new EcrImageInfo("latest", "sha256:example", null, 0) { Tags = ["latest", "v2"] });
        Assert.Contains("latest", message, StringComparison.Ordinal);
        Assert.Contains("v2", message, StringComparison.Ordinal);
    }

    [Fact]
    public void DeleteMessageShowsDigestWithoutTag()
    {
        var image = new EcrImageInfo(null, "sha256:example", null, 0);
        Assert.Contains(image.Digest, EcrImagesPage.GetDeleteMessage(image), StringComparison.Ordinal);
    }
}
