namespace CloudManager.Services;

using CloudManager.Models.Aws.Lambda;

public sealed class JobExecutionServiceTests
{
    [Fact]
    public void FailedLambdaInvocationThrowsWithPayload()
    {
        var result = new LambdaInvokeResult(200, "Unhandled", "{\"errorMessage\":\"failed\"}", null);
        var exception = Assert.Throws<InvalidOperationException>(() => JobExecutionService.GetLambdaInvocationMessage("function", result));
        Assert.Contains(result.Payload, exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void SuccessfulLambdaInvocationReturnsMessage()
    {
        var result = new LambdaInvokeResult(202, null, string.Empty, null);
        Assert.Equal("Invoked: function status=202", JobExecutionService.GetLambdaInvocationMessage("function", result));
    }

    [Fact]
    public void InvalidationPathsUseLineSeparators()
    {
        Assert.Equal(["/first", "/second"], JobExecutionService.GetInvalidationPaths(" /first\r\n\n /second \n"));
    }
}
