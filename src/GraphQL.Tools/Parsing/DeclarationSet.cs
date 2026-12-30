using System.Collections;
using GraphQLParser.AST;

namespace GraphQL.Tools.Parsing;

internal enum DeclarationKind
{
    Object,
    Interface,
    Enum,
    Union,
}

/// <summary>
/// A GraphQL type definition merged with all of its <c>extend</c> blocks.
/// </summary>
internal sealed class Declaration(DeclarationKind kind, string name)
{
    public DeclarationKind Kind { get; } = kind;

    public string Name { get; } = name;

    public List<string> Interfaces { get; } = [];

    public List<GraphQLFieldDefinition> Fields { get; } = [];

    public List<string> EnumValues { get; } = [];

    public List<string> UnionMembers { get; } = [];
}

/// <summary>
/// The type definitions of a schema document, in the order they first appear.
/// </summary>
internal sealed class DeclarationSet : IEnumerable<Declaration>
{
    private readonly List<Declaration> _declarations = [];
    private readonly Dictionary<(DeclarationKind Kind, string Name), Declaration> _lookup = [];

    public static DeclarationSet From(GraphQLDocument document)
    {
        var set = new DeclarationSet();

        foreach (var definition in document.Definitions)
        {
            switch (definition)
            {
                case GraphQLObjectTypeDefinition type:
                    set.Get(DeclarationKind.Object, type.Name).AddObjectParts(type.Interfaces, type.Fields);
                    break;
                case GraphQLObjectTypeExtension extension:
                    set.Get(DeclarationKind.Object, extension.Name).AddObjectParts(extension.Interfaces, extension.Fields);
                    break;
                case GraphQLInterfaceTypeDefinition type:
                    set.Get(DeclarationKind.Interface, type.Name).AddObjectParts(interfaces: null, type.Fields);
                    break;
                case GraphQLInterfaceTypeExtension extension:
                    set.Get(DeclarationKind.Interface, extension.Name).AddObjectParts(interfaces: null, extension.Fields);
                    break;
                case GraphQLEnumTypeDefinition type:
                    set.Get(DeclarationKind.Enum, type.Name).AddEnumValues(type.Values);
                    break;
                case GraphQLEnumTypeExtension extension:
                    set.Get(DeclarationKind.Enum, extension.Name).AddEnumValues(extension.Values);
                    break;
                case GraphQLUnionTypeDefinition type:
                    set.Get(DeclarationKind.Union, type.Name).AddUnionMembers(type.Types);
                    break;
                case GraphQLUnionTypeExtension extension:
                    set.Get(DeclarationKind.Union, extension.Name).AddUnionMembers(extension.Types);
                    break;
                default:
                    // Scalars, inputs, directives, schema definitions and executable definitions produce no C# types.
                    break;
            }
        }

        return set;
    }

    public IEnumerator<Declaration> GetEnumerator() => _declarations.GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    private Declaration Get(DeclarationKind kind, GraphQLName name)
    {
        var key = (kind, name.StringValue);

        if (!_lookup.TryGetValue(key, out var declaration))
        {
            declaration = new Declaration(kind, name.StringValue);
            _lookup.Add(key, declaration);
            _declarations.Add(declaration);
        }

        return declaration;
    }
}

file static class DeclarationExtensions
{
    extension(Declaration declaration)
    {
        public void AddObjectParts(GraphQLImplementsInterfaces? interfaces, GraphQLFieldsDefinition? fields)
        {
            if (interfaces is not null)
            {
                declaration.Interfaces.AddRange(interfaces.Items.Select(static type => type.Name.StringValue));
            }

            if (fields is not null)
            {
                declaration.Fields.AddRange(fields.Items);
            }
        }

        public void AddEnumValues(GraphQLEnumValuesDefinition? values)
        {
            if (values is not null)
            {
                declaration.EnumValues.AddRange(values.Items.Select(static value => value.Name.StringValue));
            }
        }

        public void AddUnionMembers(GraphQLUnionMemberTypes? members)
        {
            if (members is not null)
            {
                declaration.UnionMembers.AddRange(members.Items.Select(static type => type.Name.StringValue));
            }
        }
    }
}
