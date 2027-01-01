namespace CloudManager.Services;

using Amazon.ECR;
using Amazon.ECR.Model;

using CloudManager.Services.Aws;

public sealed class EcrServiceTests
{
    [Fact]
    public void FailedDeletionIsRejectedWithReason()
    {
        var response = new BatchDeleteImageResponse
        {
            Failures =
            [
                new ImageFailure
                {
                    FailureCode = ImageFailureCode.ImageNotFound,
                    FailureReason = "image missing",
                    ImageId = new ImageIdentifier { ImageDigest = "sha256:missing" }
                }
            ]
        };

        var exception = Assert.Throws<InvalidOperationException>(() => EcrService.ValidateDeleteResponse(response));

        Assert.Contains("image missing", exception.Message, StringComparison.Ordinal);
        Assert.Contains("sha256:missing", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void SuccessfulDeletionIsAccepted()
    {
        EcrService.ValidateDeleteResponse(new BatchDeleteImageResponse { Failures = [] });
    }

    [Fact]
    public void ImageKeepsAllTags()
    {
        var image = EcrService.ToImageInfo(new ImageDetail { ImageTags = ["latest", "v2"], ImageDigest = "sha256:example" });

        Assert.Equal(["latest", "v2"], image.Tags);
    }
}
