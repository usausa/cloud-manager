namespace CloudManager.Services;

using Amazon.ECS;
using Amazon.ECS.Model;
using Amazon.Route53;
using Amazon.Route53.Model;

using CloudManager.Models.Aws.Lambda;
using CloudManager.Services.Aws;

using NSubstitute;

using Task = System.Threading.Tasks.Task;

public sealed class AwsReviewTests
{
    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(10)]
    [InlineData(11)]
    [InlineData(100)]
    [InlineData(101)]
    public async Task DescribeRequestsRespectLimits(int count)
    {
        var token = TestContext.Current.CancellationToken;
        var arns = Enumerable.Range(0, count).Select(static i => $"arn-{i}").ToList();
        var client = Substitute.For<IAmazonECS>();
        client.ListClustersAsync(Arg.Any<ListClustersRequest>(), token).Returns(new ListClustersResponse { ClusterArns = arns });
        client.ListServicesAsync(Arg.Any<ListServicesRequest>(), token).Returns(new ListServicesResponse { ServiceArns = arns });
        client.ListTasksAsync(Arg.Any<ListTasksRequest>(), token).Returns(new ListTasksResponse { TaskArns = arns });
        var clusterBatches = new List<List<string>>();
        var serviceBatches = new List<List<string>>();
        var taskBatches = new List<List<string>>();
        client.DescribeClustersAsync(Arg.Any<DescribeClustersRequest>(), token).Returns(call =>
        {
            var values = call.Arg<DescribeClustersRequest>().Clusters;
            clusterBatches.Add(values);
            return new DescribeClustersResponse { Clusters = values.Select(static arn => new Cluster { ClusterArn = arn }).ToList() };
        });
        client.DescribeServicesAsync(Arg.Any<DescribeServicesRequest>(), token).Returns(call =>
        {
            var values = call.Arg<DescribeServicesRequest>().Services;
            serviceBatches.Add(values);
            return new DescribeServicesResponse { Services = values.Select(static arn => new Service { ServiceName = arn }).ToList() };
        });
        client.DescribeTasksAsync(Arg.Any<DescribeTasksRequest>(), token).Returns(call =>
        {
            var values = call.Arg<DescribeTasksRequest>().Tasks;
            taskBatches.Add(values);
            return new DescribeTasksResponse { Tasks = values.Select(static arn => new Amazon.ECS.Model.Task { TaskArn = arn }).ToList() };
        });
        var service = new EcsService(() => client);

        Assert.Equal(count, (await service.ListClustersAsync(token)).Count);
        Assert.Equal(count, (await service.ListServicesAsync("cluster", token)).Count);
        Assert.Equal(count, (await service.ListTasksAsync("cluster", null, token)).Count);
        Assert.Equal(arns, clusterBatches.SelectMany(static batch => batch));
        Assert.Equal(arns, serviceBatches.SelectMany(static batch => batch));
        Assert.Equal(arns, taskBatches.SelectMany(static batch => batch));
        Assert.All(clusterBatches, static batch => Assert.InRange(batch.Count, 1, 100));
        Assert.All(serviceBatches, static batch => Assert.InRange(batch.Count, 1, 10));
        Assert.All(taskBatches, static batch => Assert.InRange(batch.Count, 1, 100));
    }

    [Fact]
    public async Task RecordPaginationRetainsIdentifier()
    {
        var token = TestContext.Current.CancellationToken;
        var client = Substitute.For<IAmazonRoute53>();
        var requests = new List<ListResourceRecordSetsRequest>();
        client.ListResourceRecordSetsAsync(Arg.Any<ListResourceRecordSetsRequest>(), token).Returns(call =>
        {
            requests.Add(call.Arg<ListResourceRecordSetsRequest>());
            return new ListResourceRecordSetsResponse
            {
                ResourceRecordSets = [],
                IsTruncated = requests.Count == 1,
                NextRecordName = "example.com.",
                NextRecordType = Amazon.Route53.RRType.A,
                NextRecordIdentifier = "weighted-2"
            };
        });

        await new Route53Service(() => client).ListRecordSetsAsync("zone", token);

        Assert.Equal(2, requests.Count);
        Assert.Null(requests[0].StartRecordIdentifier);
        Assert.Equal("weighted-2", requests[1].StartRecordIdentifier);
    }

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
