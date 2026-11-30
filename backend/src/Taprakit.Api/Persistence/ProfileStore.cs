namespace Taprakit.Api.Persistence;

internal sealed class ProfileStore(IAmazonDynamoDB dynamo, IOptions<DynamoDbOptions> options)
{
    private string Table => options.Value.TableName;

    public async Task<Profile> GetAsync(CancellationToken ct)
    {
        var response = await dynamo.GetItemAsync(new GetItemRequest
        {
            TableName = Table,
            Key = Keys.Key(Keys.ProfilePk, Keys.ProfileSk),
        }, ct);

        if (response.Item is not { Count: > 0 } item)
            return Profile.Default;

        return new Profile(
            item["DisplayName"].S,
            item.TryGetValue("Bio", out var bio) ? bio.S : string.Empty,
            item.TryGetValue("AvatarUrl", out var avatar) ? new Uri(avatar.S) : null);
    }

    public Task PutAsync(Profile profile, CancellationToken ct)
    {
        var item = Keys.Key(Keys.ProfilePk, Keys.ProfileSk);
        item["DisplayName"] = new AttributeValue { S = profile.DisplayName };
        if (!string.IsNullOrEmpty(profile.Bio))
            item["Bio"] = new AttributeValue { S = profile.Bio };
        if (profile.AvatarUrl is not null)
            item["AvatarUrl"] = new AttributeValue { S = profile.AvatarUrl.ToString() };

        return dynamo.PutItemAsync(new PutItemRequest { TableName = Table, Item = item }, ct);
    }
}
