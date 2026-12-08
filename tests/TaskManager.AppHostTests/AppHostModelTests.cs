namespace TaskManager.AppHostTests;

/// <summary>
/// Verifies the local-stack composition without starting containers (S-01-04 AC1, AC5).
/// The full stack is exercised manually or in a Docker-enabled run: dotnet run --project src/TaskManager.AppHost.
/// </summary>
[Trait("Story", "S-01-04")]
public sealed class AppHostModelTests
{
    private static async Task<IDistributedApplicationTestingBuilder> CreateAsync() =>
        await DistributedApplicationTestingBuilder.CreateAsync<Program>(TestContext.Current.CancellationToken);

    [Fact]
    public async Task Should_DefineEveryLocalStackResource()
    {
        await using var builder = await CreateAsync();

        var names = builder.Resources.Select(r => r.Name).ToHashSet(StringComparer.Ordinal);

        Assert.Superset(new HashSet<string>(StringComparer.Ordinal)
            { "sql", "taskmanager", "storage", "blobs", "messaging", "domain-events", "api", "worker", "web" }, names);
    }

    [Theory]
    [InlineData("api", "taskmanager")]
    [InlineData("worker", "taskmanager")]
    [InlineData("web", "api")]
    public async Task Should_WaitForDependency_BeforeStarting(string resource, string dependency)
    {
        await using var builder = await CreateAsync();

        var waits = Resource(builder, resource).Annotations.OfType<WaitAnnotation>().Select(w => w.Resource.Name);

        Assert.Contains(dependency, waits);
    }

    [Theory]
    [InlineData("api", "taskmanager")]
    [InlineData("api", "blobs")]
    [InlineData("api", "messaging")]
    [InlineData("worker", "taskmanager")]
    [InlineData("worker", "messaging")]
    [InlineData("web", "api")]
    public async Task Should_ReferenceDependency(string resource, string dependency)
    {
        await using var builder = await CreateAsync();

        var references = Resource(builder, resource).Annotations.OfType<ResourceRelationshipAnnotation>()
            .Where(a => a.Type == "Reference").Select(a => a.Resource.Name);

        Assert.Contains(dependency, references);
    }

    [Fact]
    public async Task Should_ProbeApiAndWorkerReadiness()
    {
        await using var builder = await CreateAsync();

        foreach (var name in new[] { "api", "worker" })
        {
            Assert.NotEmpty(Resource(builder, name).Annotations.OfType<HealthCheckAnnotation>());
        }
    }

    [Fact]
    public async Task Should_RunEmulators_Instead_Of_AzureResources()
    {
        await using var builder = await CreateAsync();

        Assert.True(Resource(builder, "storage").IsEmulator(), "storage should run as the Azurite emulator");
        Assert.True(Resource(builder, "messaging").IsEmulator(), "messaging should run as the Service Bus emulator");
    }

    [Fact]
    public async Task Should_GiveEveryServiceBusTopic_AtLeastOneSubscription()
    {
        // The Service Bus emulator exits on start when any topic has no subscription.
        await using var builder = await CreateAsync();

        var topics = builder.Resources.OfType<AzureServiceBusTopicResource>().ToList();
        var subscriptions = builder.Resources.OfType<AzureServiceBusSubscriptionResource>().ToList();

        Assert.NotEmpty(topics);
        Assert.All(topics, topic => Assert.Contains(subscriptions, s => s.Parent == topic));
    }

    [Fact]
    public async Task Should_SubscribeWorker_ToDomainEvents()
    {
        await using var builder = await CreateAsync();

        var subscription = Assert.Single(builder.Resources.OfType<AzureServiceBusSubscriptionResource>(),
            s => s.Parent.TopicName == "domain-events");

        Assert.Equal("worker", subscription.SubscriptionName);
    }

    private static IResource Resource(IDistributedApplicationTestingBuilder builder, string name) =>
        builder.Resources.Single(r => r.Name == name);
}
