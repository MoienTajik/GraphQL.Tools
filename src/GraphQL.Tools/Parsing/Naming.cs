using Microsoft.CodeAnalysis.CSharp;

namespace GraphQL.Tools.Parsing;

/// <summary>
/// Maps GraphQL names to C# names.
/// </summary>
internal static class Naming
{
    extension(string name)
    {
        /// <summary>Upper-cases the first character and leaves the rest untouched.</summary>
        public string ToPascalCase()
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                return string.Empty;
            }

            var first = char.ToUpperInvariant(name[0]);

            return first == name[0] ? name : first + name[1..];
        }

        /// <summary>Prefixes the name with <c>@</c> when it is a reserved C# keyword.</summary>
        public string EscapeKeyword() =>
            SyntaxFacts.GetKeywordKind(name) == SyntaxKind.None ? name : "@" + name;

        /// <summary>Maps the built-in GraphQL scalars to C# types. Every other name is used as is.</summary>
        public string ToClrTypeName() => name switch
        {
            "Int" => "int",
            "Float" => "float",
            "String" => "string",
            "Boolean" => "bool",
            "ID" => "Guid",
            _ => name.EscapeKeyword(),
        };
    }
}
