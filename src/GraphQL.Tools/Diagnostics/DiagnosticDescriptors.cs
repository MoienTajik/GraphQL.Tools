using Microsoft.CodeAnalysis;

namespace GraphQL.Tools.Diagnostics;

internal static class DiagnosticDescriptors
{
    private const string Category = "GraphQL.Tools";

    public static readonly DiagnosticDescriptor InvalidSchema = new(
        id: "GQLT001",
        title: "Invalid GraphQL schema",
        messageFormat: "The GraphQL schema could not be parsed: {0}",
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor UnknownVisitor = new(
        id: "GQLT002",
        title: "Unknown GraphQL visitor",
        messageFormat: "The visitor '{0}' is not known, the available visitors are Class, Interface, Enum, Union and Argument",
        category: Category,
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor EmptySchema = new(
        id: "GQLT003",
        title: "Empty GraphQL schema",
        messageFormat: "The GraphQL schema file '{0}' is empty, so nothing is generated for it",
        category: Category,
        defaultSeverity: DiagnosticSeverity.Warning,
        isEnabledByDefault: true);
}
