namespace GraphQL.Tools.Model;

/// <summary>
/// A C# type to generate. The hierarchy is closed, so switches over it are checked for exhaustiveness.
/// </summary>
internal closed record TypeModel(string Name);

/// <summary>A class, generated from a GraphQL <c>type</c>, <c>union</c> or field argument list.</summary>
internal sealed record ClassModel(string Name, EquatableArray<string> Interfaces, EquatableArray<PropertyModel> Properties)
    : TypeModel(Name);

/// <summary>An interface, generated from a GraphQL <c>interface</c>.</summary>
internal sealed record InterfaceModel(string Name, EquatableArray<PropertyModel> Properties)
    : TypeModel(Name);

/// <summary>An enum, generated from a GraphQL <c>enum</c>.</summary>
internal sealed record EnumModel(string Name, EquatableArray<string> Values)
    : TypeModel(Name);

/// <summary>An auto-property of a generated class or interface.</summary>
/// <param name="Name">The PascalCase property name.</param>
/// <param name="Type">The C# element type name.</param>
/// <param name="IsArray">Whether the GraphQL type is a list.</param>
/// <param name="IsNullable">Whether the GraphQL type is nullable (not wrapped in <c>!</c>).</param>
internal sealed record PropertyModel(string Name, string Type, bool IsArray, bool IsNullable);
