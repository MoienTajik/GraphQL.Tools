using GraphQL.Tools.Model;
using Microsoft.CodeAnalysis.Diagnostics;

namespace GraphQL.Tools;

/// <summary>
/// The per-file settings read from the metadata of a <c>GraphQL</c> MSBuild item.
/// </summary>
/// <param name="Visitors">The visitors to run.</param>
/// <param name="AdditionalNamespaces">Namespaces to import in the generated file.</param>
/// <param name="UnknownVisitors">Visitor names that could not be resolved.</param>
internal sealed record GenerationOptions(
    VisitorKinds Visitors,
    EquatableArray<string> AdditionalNamespaces,
    EquatableArray<string> UnknownVisitors)
{
    public const string VisitorsKey = "build_metadata.GraphQL.Visitors";
    public const string AdditionalNamespacesKey = "build_metadata.GraphQL.AdditionalNamespaces";

    private static readonly char[] s_separator = [','];

    public static GenerationOptions Default { get; } = new(VisitorKinds.All, [], []);

    public static GenerationOptions From(AnalyzerConfigOptions options)
    {
        options.TryGetValue(VisitorsKey, out var visitors);
        options.TryGetValue(AdditionalNamespacesKey, out var additionalNamespaces);

        return Parse(visitors, additionalNamespaces);
    }

    public static GenerationOptions Parse(string? commaSeparatedVisitors, string? commaSeparatedNamespaces)
    {
        var visitorNames = Split(commaSeparatedVisitors);
        var visitors = VisitorKinds.None;
        List<string>? unknownVisitors = null;

        foreach (var name in visitorNames)
        {
            if (TryParseVisitor(name, out var visitor))
            {
                visitors |= visitor;
            }
            else
            {
                (unknownVisitors ??= []).Add(name);
            }
        }

        // No Visitors metadata means every visitor runs.
        if (visitorNames.Length == 0)
        {
            visitors = VisitorKinds.All;
        }

        return new GenerationOptions(
            visitors,
            Split(commaSeparatedNamespaces).Distinct(StringComparer.Ordinal).ToEquatableArray(),
            unknownVisitors?.ToEquatableArray() ?? []);
    }

    private static bool TryParseVisitor(string name, out VisitorKinds visitor)
    {
        visitor = name.ToUpperInvariant() switch
        {
            "CLASS" => VisitorKinds.Class,
            "INTERFACE" => VisitorKinds.Interface,
            "ENUM" => VisitorKinds.Enum,
            "UNION" => VisitorKinds.Union,
            "ARGUMENT" => VisitorKinds.Argument,
            _ => VisitorKinds.None,
        };

        return visitor != VisitorKinds.None;
    }

    private static string[] Split(string? commaSeparated) =>
        commaSeparated is null
            ? []
            : [.. commaSeparated.Split(s_separator).Select(static value => value.Trim()).Where(static value => value.Length > 0)];
}
