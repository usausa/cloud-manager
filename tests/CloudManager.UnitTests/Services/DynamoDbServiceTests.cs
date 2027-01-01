namespace CloudManager.Services;

using Amazon;
using Amazon.DynamoDBv2.Model;

using CloudManager.Services.Aws;

public sealed class DynamoDbServiceTests
{
    static DynamoDbServiceTests() => AWSConfigs.InitializeCollections = true;

    public static TheoryData<AttributeValue, string> Values =>
    [
        (new() { BOOL = true }, "true"),
        (new() { BOOL = false }, "false"),
        (new() { NULL = true }, "(null)"),
        (new() { IsLSet = true }, "(list:0)"),
        (new() { IsMSet = true }, "(map:0)"),
        (new() { SS = ["a", "b"] }, "[a, b]"),
        (new() { NS = ["1", "2"] }, "[1, 2]"),
        (new() { L = [new() { S = "a" }] }, "(list:1)"),
        (new() { M = new() { ["k"] = new() { S = "v" } } }, "(map:1)"),
        (new(), string.Empty)
    ];

    [Theory]
    [MemberData(nameof(Values))]
    public void ValuesPreserveTheirType(AttributeValue value, string expected)
    {
        Assert.Equal(expected, DynamoDbService.AttributeValueToString(value));
    }
}
