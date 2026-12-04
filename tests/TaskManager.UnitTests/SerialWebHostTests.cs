namespace TaskManager.UnitTests;

/// <summary>
/// Test classes that start a <c>WebApplicationFactory</c> share this collection and never run in parallel
/// with each other. Factories intercept host construction through a process-wide DiagnosticListener, so two
/// factories building concurrently can pick up each other's settings (flaky test found in S-01-04).
/// </summary>
[CollectionDefinition(Name, DisableParallelization = true)]
public sealed class SerialWebHostTests
{
    public const string Name = "Web host";
}
