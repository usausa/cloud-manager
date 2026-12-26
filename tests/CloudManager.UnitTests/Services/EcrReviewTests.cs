namespace CloudManager.Services;

using Amazon.ECR;
using Amazon.ECR.Model;

using CloudManager.Host.Components.Pages;
using CloudManager.Models.Aws.Ecr;
using CloudManager.Services.Aws;

public sealed class EcrReviewTests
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
    public void ImageKeepsAllTagsForConfirmation()
    {
        var image = EcrService.ToImageInfo(new ImageDetail { ImageTags = ["latest", "v2"], ImageDigest = "sha256:example" });

        Assert.Equal(["latest", "v2"], image.Tags);
        Assert.Contains("latest", EcrImagesPage.GetDeleteMessage(image), StringComparison.Ordinal);
        Assert.Contains("v2", EcrImagesPage.GetDeleteMessage(image), StringComparison.Ordinal);
    }

    [Fact]
    public void UntaggedImageShowsDigest()
    {
        var image = new EcrImageInfo(null, "sha256:example", null, 0);
        Assert.Contains(image.Digest, EcrImagesPage.GetDeleteMessage(image), StringComparison.Ordinal);
    }
}
