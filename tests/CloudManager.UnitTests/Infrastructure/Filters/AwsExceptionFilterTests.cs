namespace CloudManager.Infrastructure.Filters;

using Amazon.Runtime;

using CloudManager.Host.Infrastructure.Filters;
using CloudManager.Infrastructure.Aws;

using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;

public sealed class AwsExceptionFilterTests
{
    public static TheoryData<Exception> ClientFailures => [new AmazonClientException("expired token"), new HttpRequestException("connection refused")];

    [Theory]
    [MemberData(nameof(ClientFailures))]
    public async Task ClientFailureReturnsBadGateway(Exception exception)
    {
        var filter = new AwsExceptionFilter();
        var result = await filter.InvokeAsync(
            new DefaultEndpointFilterInvocationContext(new DefaultHttpContext()),
            _ => throw exception).ConfigureAwait(true);
        Assert.Equal(502, Assert.IsType<ProblemHttpResult>(result).StatusCode);
    }

    [Fact]
    public async Task ProfileFailureReturnsBadRequest()
    {
        var filter = new AwsExceptionFilter();
        var result = await filter.InvokeAsync(
            new DefaultEndpointFilterInvocationContext(new DefaultHttpContext()),
            _ => throw new AwsProfileResolutionException("missing profile")).ConfigureAwait(true);
        Assert.Equal(400, Assert.IsType<ProblemHttpResult>(result).StatusCode);
    }

    [Fact]
    public async Task UnexpectedInvalidOperationIsNotClassifiedAsInputError()
    {
        var filter = new AwsExceptionFilter();
        await Assert.ThrowsAsync<InvalidOperationException>(async () => await filter.InvokeAsync(
            new DefaultEndpointFilterInvocationContext(new DefaultHttpContext()),
            _ => throw new InvalidOperationException("internal failure")).ConfigureAwait(true)).ConfigureAwait(true);
    }
}
