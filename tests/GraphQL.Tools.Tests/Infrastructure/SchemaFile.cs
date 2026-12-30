namespace GraphQL.Tools.Tests.Infrastructure;

/// <summary>
/// A <c>GraphQL</c> MSBuild item as the generator sees it: an additional file plus its item metadata.
/// </summary>
internal sealed record SchemaFile(string Path, string? Text, string? Visitors = null, string? AdditionalNamespaces = null);
