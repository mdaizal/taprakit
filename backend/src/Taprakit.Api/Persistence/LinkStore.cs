namespace Taprakit.Api.Persistence;

/// <summary>Reads and writes links. All links live in one partition (PK = LINK); a single owner has at most a few hundred.</summary>
internal sealed class LinkStore(IAmazonDynamoDB dynamo, IOptions<DynamoDbOptions> options)
{
    private string Table => options.Value.TableName;

    public async Task<IReadOnlyList<Link>> ListAsync(CancellationToken ct)
    {
        var links = new List<Link>();
        Dictionary<string, AttributeValue>? startKey = null;
        do
        {
            var response = await dynamo.QueryAsync(new QueryRequest
            {
                TableName = Table,
                KeyConditionExpression = "PK = :pk",
                ExpressionAttributeValues = new Dictionary<string, AttributeValue>(StringComparer.Ordinal)
                {
                    [":pk"] = new AttributeValue { S = Keys.LinkPk },
                },
                ExclusiveStartKey = startKey,
            }, ct);

            links.AddRange((response.Items ?? []).Select(FromItem));
            startKey = response.LastEvaluatedKey is { Count: > 0 } next ? next : null;
        }
        while (startKey is not null);

        return [.. links.OrderBy(l => l.SortOrder).ThenBy(l => l.CreatedAt)];
    }

    public async Task<Link?> GetAsync(Guid id, CancellationToken ct)
    {
        var response = await dynamo.GetItemAsync(new GetItemRequest
        {
            TableName = Table,
            Key = Keys.Key(Keys.LinkPk, Keys.LinkSk(id)),
        }, ct);

        return response.Item is { Count: > 0 } item ? FromItem(item) : null;
    }

    public Task PutAsync(Link link, CancellationToken ct) =>
        dynamo.PutItemAsync(new PutItemRequest { TableName = Table, Item = ToItem(link) }, ct);

    /// <returns>False when the link did not exist.</returns>
    public async Task<bool> DeleteAsync(Guid id, CancellationToken ct)
    {
        var response = await dynamo.DeleteItemAsync(new DeleteItemRequest
        {
            TableName = Table,
            Key = Keys.Key(Keys.LinkPk, Keys.LinkSk(id)),
            ReturnValues = ReturnValue.ALL_OLD,
        }, ct);

        return response.Attributes is { Count: > 0 };
    }

    /// <summary>Sets SortOrder for each existing link. Ids that no longer exist are skipped.</summary>
    public async Task SetSortOrderAsync(IReadOnlyList<Guid> orderedIds, DateTimeOffset now, CancellationToken ct)
    {
        for (var i = 0; i < orderedIds.Count; i++)
        {
            try
            {
                await dynamo.UpdateItemAsync(new UpdateItemRequest
                {
                    TableName = Table,
                    Key = Keys.Key(Keys.LinkPk, Keys.LinkSk(orderedIds[i])),
                    ConditionExpression = "attribute_exists(PK)",
                    UpdateExpression = "SET SortOrder = :order, UpdatedAt = :now",
                    ExpressionAttributeValues = new Dictionary<string, AttributeValue>(StringComparer.Ordinal)
                    {
                        [":order"] = new AttributeValue { N = i.ToString(CultureInfo.InvariantCulture) },
                        [":now"] = new AttributeValue { S = now.ToString("O", CultureInfo.InvariantCulture) },
                    },
                }, ct);
            }
            catch (ConditionalCheckFailedException)
            {
                // Deleted in the meantime; nothing to order.
            }
        }
    }

    private static Dictionary<string, AttributeValue> ToItem(Link link)
    {
        var item = Keys.Key(Keys.LinkPk, Keys.LinkSk(link.Id));
        item["Id"] = new AttributeValue { S = link.Id.ToString("N") };
        item["Kind"] = new AttributeValue { S = link.Kind.ToString() };
        item["Title"] = new AttributeValue { S = link.Title };
        item["Url"] = new AttributeValue { S = link.Url.ToString() };
        item["Enabled"] = new AttributeValue { BOOL = link.Enabled };
        item["SortOrder"] = new AttributeValue { N = link.SortOrder.ToString(CultureInfo.InvariantCulture) };
        item["CreatedAt"] = new AttributeValue { S = link.CreatedAt.ToString("O", CultureInfo.InvariantCulture) };
        item["UpdatedAt"] = new AttributeValue { S = link.UpdatedAt.ToString("O", CultureInfo.InvariantCulture) };
        if (!string.IsNullOrEmpty(link.Platform))
            item["Platform"] = new AttributeValue { S = link.Platform };
        return item;
    }

    private static Link FromItem(Dictionary<string, AttributeValue> item) => new(
        Guid.ParseExact(item["Id"].S, "N"),
        Enum.Parse<LinkKind>(item["Kind"].S),
        item["Title"].S,
        new Uri(item["Url"].S),
        item.TryGetValue("Platform", out var platform) ? platform.S : null,
        item["Enabled"].BOOL == true,
        int.Parse(item["SortOrder"].N, CultureInfo.InvariantCulture),
        DateTimeOffset.Parse(item["CreatedAt"].S, CultureInfo.InvariantCulture),
        DateTimeOffset.Parse(item["UpdatedAt"].S, CultureInfo.InvariantCulture));
}
