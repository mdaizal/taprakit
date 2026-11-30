namespace Taprakit.Api.Persistence;

/// <summary>One counter item per day, per source (visits) or per link and source (clicks). Counters use atomic ADD.</summary>
internal sealed class StatsStore(IAmazonDynamoDB dynamo, IOptions<DynamoDbOptions> options)
{
    private string Table => options.Value.TableName;

    public Task IncrementVisitAsync(DateOnly day, string source, CancellationToken ct) =>
        IncrementAsync(day, Keys.VisitSk(source), ct);

    public Task IncrementClickAsync(DateOnly day, Guid linkId, string source, CancellationToken ct) =>
        IncrementAsync(day, Keys.ClickSk(linkId, source), ct);

    /// <summary>Every counter recorded on one day, keyed by sort key (VISIT#src or CLICK#linkId#src).</summary>
    public async Task<IReadOnlyList<(string SortKey, long Count)>> GetDayAsync(DateOnly day, CancellationToken ct)
    {
        var counters = new List<(string, long)>();
        Dictionary<string, AttributeValue>? startKey = null;
        do
        {
            var response = await dynamo.QueryAsync(new QueryRequest
            {
                TableName = Table,
                KeyConditionExpression = "PK = :pk",
                ExpressionAttributeValues = new Dictionary<string, AttributeValue>(StringComparer.Ordinal)
                {
                    [":pk"] = new AttributeValue { S = Keys.StatPk(day) },
                },
                ExclusiveStartKey = startKey,
            }, ct);

            counters.AddRange((response.Items ?? []).Select(item =>
                (item[Keys.Sk].S, long.Parse(item["Count"].N, CultureInfo.InvariantCulture))));
            startKey = response.LastEvaluatedKey is { Count: > 0 } next ? next : null;
        }
        while (startKey is not null);

        return counters;
    }

    private async Task IncrementAsync(DateOnly day, string sortKey, CancellationToken ct) =>
        await dynamo.UpdateItemAsync(new UpdateItemRequest
        {
            TableName = Table,
            Key = Keys.Key(Keys.StatPk(day), sortKey),
            UpdateExpression = "ADD #count :one",
            ExpressionAttributeNames = new Dictionary<string, string>(StringComparer.Ordinal) { ["#count"] = "Count" },
            ExpressionAttributeValues = new Dictionary<string, AttributeValue>(StringComparer.Ordinal)
            {
                [":one"] = new AttributeValue { N = "1" },
            },
        }, ct);
}
