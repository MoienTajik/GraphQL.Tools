using GraphQL.Tools.Diagnostics;
using GraphQL.Tools.Model;
using GraphQLParser;
using GraphQLParser.AST;
using GraphQLParser.Exceptions;
using Microsoft.CodeAnalysis.Text;

namespace GraphQL.Tools.Parsing;

/// <summary>
/// Reads a GraphQL schema file and extracts the C# types to generate for it.
/// </summary>
internal static class SchemaParser
{
    private static readonly ParserOptions s_parserOptions = new() { Ignore = IgnoreOptions.All };

    public static SchemaModel Parse(string path, SourceText? text, GenerationOptions options)
    {
        List<DiagnosticInfo> diagnostics =
        [
            .. options.UnknownVisitors.Select(visitor => new DiagnosticInfo(DiagnosticDescriptors.UnknownVisitor, path, default, default, visitor)),
        ];

        var source = text?.ToString();

        if (string.IsNullOrWhiteSpace(source))
        {
            diagnostics.Add(new DiagnosticInfo(DiagnosticDescriptors.EmptySchema, path, default, default, path));

            return new SchemaModel(path, options.AdditionalNamespaces, [], diagnostics.ToEquatableArray());
        }

        GraphQLDocument document;

        try
        {
            document = Parser.Parse(source, s_parserOptions);
        }
        catch (GraphQLParserException exception)
        {
            diagnostics.Add(ToDiagnostic(path, text!, exception));

            return new SchemaModel(path, options.AdditionalNamespaces, [], diagnostics.ToEquatableArray());
        }

        var types = ExtractTypes(document, options.Visitors);

        return new SchemaModel(path, options.AdditionalNamespaces, types, diagnostics.ToEquatableArray());
    }

    private static EquatableArray<TypeModel> ExtractTypes(GraphQLDocument document, VisitorKinds visitors)
    {
        var declarations = DeclarationSet.From(document);
        List<TypeModel> types = [];

        // Types come first in schema order, argument classes follow.
        foreach (var declaration in declarations)
        {
            var type = declaration.Kind switch
            {
                DeclarationKind.Object when visitors.HasFlag(VisitorKinds.Class) =>
                    new ClassModel(
                        declaration.Name.EscapeKeyword(),
                        declaration.Interfaces.Select(static name => name.EscapeKeyword()).ToEquatableArray(),
                        declaration.Fields.Select(static field => ToProperty(field.Name.StringValue, field.Type)).ToEquatableArray()),

                DeclarationKind.Interface when visitors.HasFlag(VisitorKinds.Interface) =>
                    new InterfaceModel(
                        declaration.Name.EscapeKeyword(),
                        declaration.Fields.Select(static field => ToProperty(field.Name.StringValue, field.Type)).ToEquatableArray()),

                DeclarationKind.Enum when visitors.HasFlag(VisitorKinds.Enum) =>
                    new EnumModel(
                        declaration.Name.EscapeKeyword(),
                        declaration.EnumValues.Select(static value => value.EscapeKeyword()).ToEquatableArray()),

                // A union becomes a class with one nullable property per member type.
                DeclarationKind.Union when visitors.HasFlag(VisitorKinds.Union) =>
                    new ClassModel(
                        declaration.Name.EscapeKeyword(),
                        [],
                        declaration.UnionMembers
                            .Select(static member => new PropertyModel(member.ToPascalCase(), member.ToClrTypeName(), IsArray: false, IsNullable: true))
                            .ToEquatableArray()),

                _ => (TypeModel?)null,
            };

            if (type is not null)
            {
                types.Add(type);
            }
        }

        if (visitors.HasFlag(VisitorKinds.Argument))
        {
            types.AddRange(
                from declaration in declarations
                where declaration.Kind == DeclarationKind.Object
                from field in declaration.Fields
                where field.Arguments is { Count: > 0 }
                select new ClassModel(
                    $"{declaration.Name}_{field.Name.StringValue.ToPascalCase()}_Arguments",
                    [],
                    field.Arguments.Select(static argument => ToProperty(argument.Name.StringValue, argument.Type)).ToEquatableArray()));
        }

        return types.ToEquatableArray();
    }

    private static PropertyModel ToProperty(string name, GraphQLType type)
    {
        var isNullable = type is not GraphQLNonNullType;
        var unwrapped = type is GraphQLNonNullType nonNull ? nonNull.Type : type;

        return new PropertyModel(name.ToPascalCase(), GetNamedType(type).ToClrTypeName(), IsArray: unwrapped is GraphQLListType, isNullable);
    }

    private static string GetNamedType(GraphQLType type)
    {
        while (true)
        {
            switch (type)
            {
                case GraphQLNonNullType nonNull:
                    type = nonNull.Type;
                    break;
                case GraphQLListType list:
                    type = list.Type;
                    break;
                case GraphQLNamedType named:
                    return named.Name.StringValue;
                default:
                    throw new NotSupportedException($"Unsupported GraphQL type node '{type.Kind}'.");
            }
        }
    }

    private static DiagnosticInfo ToDiagnostic(string path, SourceText text, GraphQLParserException exception)
    {
        // The parser reports one-based lines and columns.
        var line = Math.Min(Math.Max(exception.Location.Line - 1, 0), text.Lines.Count - 1);
        var textLine = text.Lines[line];
        var column = Math.Min(Math.Max(exception.Location.Column - 1, 0), textLine.Span.Length);
        var position = new LinePosition(line, column);

        return new DiagnosticInfo(
            DiagnosticDescriptors.InvalidSchema,
            path,
            new TextSpan(textLine.Start + column, 0),
            new LinePositionSpan(position, position),
            exception.Description);
    }
}
