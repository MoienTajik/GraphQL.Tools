using GraphQL.Tools.Diagnostics;

namespace GraphQL.Tools.Model;

/// <summary>
/// Everything the generator extracts from one GraphQL schema file.
/// </summary>
/// <param name="Path">The schema file path.</param>
/// <param name="AdditionalNamespaces">Namespaces to import in the generated file.</param>
/// <param name="Types">The types to generate, in output order.</param>
/// <param name="Diagnostics">Problems found while reading the file.</param>
internal sealed record SchemaModel(
    string Path,
    EquatableArray<string> AdditionalNamespaces,
    EquatableArray<TypeModel> Types,
    EquatableArray<DiagnosticInfo> Diagnostics);
