# Baseline

`Schemas/` holds GraphQL schemas and `Expected/` holds what GraphQL.Tools 1.x (the `ISourceGenerator`
built on GraphQL.NET 4.6) produced for them, one section per visitor with the types sorted by name.

`BaselineParityTests` checks that the current generator still produces the same types and members.

A section that starts with `ERROR` records a crash of the 1.x generator (a `union` declared after its
member types). Those cases work now and are covered by `SchemaParserTests`.
