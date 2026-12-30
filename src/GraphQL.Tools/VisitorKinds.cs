namespace GraphQL.Tools;

/// <summary>
/// The parts of a GraphQL schema that can be turned into C# types.
/// The member names are the values accepted by the <c>Visitors</c> item metadata.
/// </summary>
[Flags]
internal enum VisitorKinds
{
    None = 0,

    /// <summary>GraphQL <c>type</c> to C# class.</summary>
    Class = 1 << 0,

    /// <summary>GraphQL <c>interface</c> to C# interface.</summary>
    Interface = 1 << 1,

    /// <summary>GraphQL <c>enum</c> to C# enum.</summary>
    Enum = 1 << 2,

    /// <summary>GraphQL <c>union</c> to C# class with one nullable property per member type.</summary>
    Union = 1 << 3,

    /// <summary>GraphQL field arguments to C# class named <c>{Type}_{Field}_Arguments</c>.</summary>
    Argument = 1 << 4,

    All = Class | Interface | Enum | Union | Argument,
}
