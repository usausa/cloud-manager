namespace CloudManager.Infrastructure.Aws;

public sealed class AwsProfileResolutionException : InvalidOperationException
{
    public AwsProfileResolutionException()
    {
    }

    public AwsProfileResolutionException(string message)
        : base(message)
    {
    }

    public AwsProfileResolutionException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
