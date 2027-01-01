namespace CloudManager.Services.Aws;

using Amazon.ECS.Model;

using CloudManager.Infrastructure.Aws;
using CloudManager.Models.Aws.Ecs;

public sealed class EcsService
{
    private readonly AwsClientFactory factory;

    public EcsService(AwsClientFactory factory)
    {
        this.factory = factory;
    }

    // Lists ECS clusters (paged)
    public async ValueTask<List<EcsClusterInfo>> ListClustersAsync(CancellationToken cancellationToken = default)
    {
        using var ecs = factory.CreateEcsClient();
        var arns = new List<string>();
        string? nextToken = null;

        do
        {
            var listResponse = await ecs.ListClustersAsync(
                new ListClustersRequest { NextToken = nextToken },
                cancellationToken);
            arns.AddRange(listResponse.ClusterArns);
            nextToken = listResponse.NextToken;
        }
        while (!String.IsNullOrEmpty(nextToken));

        if (arns.Count == 0)
        {
            return [];
        }

        var results = new List<EcsClusterInfo>();
        foreach (var batch in arns.Chunk(100))
        {
            var descResponse = await ecs.DescribeClustersAsync(
                new DescribeClustersRequest { Clusters = batch.ToList() },
                cancellationToken);
            results.AddRange((descResponse.Clusters ?? []).Select(c => new EcsClusterInfo(
                c.ClusterArn,
                c.ClusterName,
                c.Status,
                c.ActiveServicesCount.GetValueOrDefault(),
                c.RunningTasksCount.GetValueOrDefault())));
        }

        return results;
    }

    // Lists services in a cluster (paged)
    public async ValueTask<List<EcsServiceInfo>> ListServicesAsync(string clusterName, CancellationToken cancellationToken = default)
    {
        using var ecs = factory.CreateEcsClient();
        var arns = new List<string>();
        string? nextToken = null;

        do
        {
            var listResponse = await ecs.ListServicesAsync(
                new ListServicesRequest
                {
                    Cluster = clusterName,
                    NextToken = nextToken
                },
                cancellationToken);
            arns.AddRange(listResponse.ServiceArns);
            nextToken = listResponse.NextToken;
        }
        while (!String.IsNullOrEmpty(nextToken));

        if (arns.Count == 0)
        {
            return [];
        }

        var results = new List<EcsServiceInfo>();
        foreach (var batch in arns.Chunk(10))
        {
            var descResponse = await ecs.DescribeServicesAsync(
                new DescribeServicesRequest
                {
                    Cluster = clusterName,
                    Services = batch.ToList()
                },
                cancellationToken);
            results.AddRange((descResponse.Services ?? []).Select(s => new EcsServiceInfo(
                s.ServiceName,
                s.Status,
                s.DesiredCount.GetValueOrDefault(),
                s.RunningCount.GetValueOrDefault(),
                s.PendingCount.GetValueOrDefault(),
                s.TaskDefinition)));
        }

        return results;
    }

    // Changes the desired task count of a service
    public async ValueTask UpdateServiceDesiredCountAsync(string clusterName, string serviceName, int desiredCount, CancellationToken cancellationToken = default)
    {
        using var ecs = factory.CreateEcsClient();
        await ecs.UpdateServiceAsync(
            new UpdateServiceRequest
            {
                Cluster = clusterName,
                Service = serviceName,
                DesiredCount = desiredCount
            },
            cancellationToken);
    }

    // Lists tasks of a service
    public async ValueTask<List<EcsTaskInfo>> ListTasksAsync(string clusterName, string? serviceName, CancellationToken cancellationToken = default)
    {
        using var ecs = factory.CreateEcsClient();
        var arns = new List<string>();
        string? nextToken = null;
        do
        {
            var request = new ListTasksRequest { Cluster = clusterName, NextToken = nextToken };
            if (!String.IsNullOrEmpty(serviceName))
            {
                request.ServiceName = serviceName;
            }
            var listResponse = await ecs.ListTasksAsync(request, cancellationToken);
            arns.AddRange(listResponse.TaskArns);
            nextToken = listResponse.NextToken;
        }
        while (!String.IsNullOrEmpty(nextToken));

        if (arns.Count == 0)
        {
            return [];
        }

        var results = new List<EcsTaskInfo>();
        foreach (var batch in arns.Chunk(100))
        {
            var descResponse = await ecs.DescribeTasksAsync(
                new DescribeTasksRequest { Cluster = clusterName, Tasks = batch.ToList() }, cancellationToken);
            results.AddRange((descResponse.Tasks ?? []).Select(t => new EcsTaskInfo(
                t.TaskArn,
                t.TaskArn.Split('/').Last(),
                t.DesiredStatus ?? string.Empty,
                t.LastStatus ?? string.Empty,
                t.StartedBy ?? string.Empty,
                t.StartedAt == DateTime.MinValue ? null : t.StartedAt)));
        }

        return results;
    }

    // Forces a new deployment of a service to pick up image updates
    public async ValueTask ForceRedeployAsync(string clusterName, string serviceName, CancellationToken cancellationToken = default)
    {
        using var ecs = factory.CreateEcsClient();
        await ecs.UpdateServiceAsync(
            new UpdateServiceRequest
            {
                Cluster = clusterName,
                Service = serviceName,
                ForceNewDeployment = true
            },
            cancellationToken);
    }
}
