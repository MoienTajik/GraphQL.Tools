# Package smoke test

A stand-alone consumer that installs the packed `GraphQL.Tools` NuGet package from `artifacts/package/release`,
exactly like a user project would. It is not part of the solution and ignores the repository's build settings.

Run it from the repository root after packing:

```bash
dotnet pack src/GraphQL.Tools -c Release
```

```bash
cd tests/PackageSmokeTest && dotnet run
```

Its own `global.json` accepts the .NET 10 SDK and newer, so the same project proves the package works on
every supported SDK.
