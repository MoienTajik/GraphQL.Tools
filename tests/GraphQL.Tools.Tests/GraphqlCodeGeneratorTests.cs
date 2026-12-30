using System.Globalization;
using AutoFixture;
using GraphQL.Tools.Tests.Infrastructure;
using Microsoft.CodeAnalysis;

namespace GraphQL.Tools.Tests;

[TestFixture]
internal sealed class GraphqlCodeGeneratorTests
{
    private static readonly string[] s_allVisitors = ["Class", "Interface", "Enum", "Union", "Argument"];

    private Fixture _fixture = null!;
    private string _schemaPath = null!;

    [SetUp]
    public void SetUp()
    {
        _fixture = new Fixture();
        _schemaPath = $"/project/{_fixture.Create<Guid>():N}.graphql";
    }

    [Test]
    public void Run_SampleSchemaWithAllVisitors_GeneratesExpectedSource()
    {
        var run = GeneratorHarness.Run(new SchemaFile(_schemaPath, Schemas.Sample, "Class, Interface, Enum, Union, Argument", "System"));

        run.Source.Should().Be(Schemas.SampleOutput.ReplaceLineEndings("\n"));
    }

    [Test]
    public void Run_SampleSchema_GeneratesSingleFileWithStableHintName()
    {
        var run = GeneratorHarness.Run(new SchemaFile(_schemaPath, Schemas.Sample));

        run.GeneratedSources.Should().ContainSingle().Which.HintName.Should().Be("GraphQL.Tools.g.cs");
    }

    [Test]
    public void Run_SampleSchema_GeneratedCodeCompilesWithoutDiagnostics()
    {
        var run = GeneratorHarness.Run(new SchemaFile(_schemaPath, Schemas.Sample, AdditionalNamespaces: "System"));

        run.Diagnostics.Should().BeEmpty();
        run.CompilationDiagnostics.Should().BeEmpty();
    }

    [Test]
    public void Run_SchemaUsingIdScalar_CompilesWhenSystemNamespaceIsImported()
    {
        var run = GeneratorHarness.Run(new SchemaFile(_schemaPath, "type Order { id: ID! parent: ID tags: [ID!]! }", AdditionalNamespaces: "System"));

        run.CompilationDiagnostics.Should().BeEmpty();
        run.Source.Should().Contain("public Guid Id { get; set; }")
            .And.Contain("public Guid? Parent { get; set; }")
            .And.Contain("public Guid[] Tags { get; set; }");
    }

    [Test]
    public void Run_NoAdditionalFiles_GeneratesNothing()
    {
        var run = GeneratorHarness.Run();

        run.GeneratedSources.Should().BeEmpty();
        run.Diagnostics.Should().BeEmpty();
    }

    [TestCase("schema.txt")]
    [TestCase("schema.json")]
    [TestCase("schema.gqlx")]
    [TestCase("graphql")]
    [TestCase("schema.graphql.bak")]
    public void Run_AdditionalFileWithoutSchemaExtension_IsIgnored(string fileName)
    {
        var run = GeneratorHarness.Run(new SchemaFile($"/project/{fileName}", Schemas.Sample));

        run.GeneratedSources.Should().BeEmpty();
        run.Diagnostics.Should().BeEmpty();
    }

    [TestCase("schema.gql")]
    [TestCase("schema.graphql")]
    [TestCase("schema.GQL")]
    [TestCase("schema.GraphQL")]
    [TestCase("nested/folder/schema.gql")]
    public void Run_AdditionalFileWithSchemaExtension_IsGenerated(string fileName)
    {
        var run = GeneratorHarness.Run(new SchemaFile($"/project/{fileName}", "type Product { name: String! }"));

        run.GeneratedTypeNames.Should().Equal("Product");
    }

    [TestCase("Class", new[] { "Query", "Simple", "EmailIdentity", "PhoneNumberIdentity", "Human", "Droid" })]
    [TestCase("Interface", new[] { "Character" })]
    [TestCase("Enum", new[] { "Color" })]
    [TestCase("Union", new[] { "Identity" })]
    [TestCase("Argument", new[] { "Query_GetSimple_Arguments" })]
    public void Run_SingleVisitor_GeneratesOnlyTypesOfThatVisitor(string visitor, string[] expectedTypes)
    {
        var run = GeneratorHarness.Run(new SchemaFile(_schemaPath, Schemas.Sample, visitor));

        run.Diagnostics.Should().BeEmpty();
        run.GeneratedTypeNames.Should().Equal(expectedTypes);
    }

    [TestCase("Enum, Union", new[] { "Identity", "Color" })]
    [TestCase("Union,Enum", new[] { "Identity", "Color" })]
    [TestCase("Interface, Argument", new[] { "Character", "Query_GetSimple_Arguments" })]
    public void Run_SeveralVisitors_GeneratesTypesInSchemaOrderWithArgumentsLast(string visitors, string[] expectedTypes)
    {
        var run = GeneratorHarness.Run(new SchemaFile(_schemaPath, Schemas.Sample, visitors));

        run.GeneratedTypeNames.Should().Equal(expectedTypes);
    }

    [TestCase("enum")]
    [TestCase("ENUM")]
    [TestCase("  Enum  ")]
    [TestCase("Enum,")]
    [TestCase(",Enum,,")]
    [TestCase("Enum, enum")]
    public void Run_VisitorNameWithDifferentCasingWhitespaceOrDuplicates_IsAccepted(string visitors)
    {
        var run = GeneratorHarness.Run(new SchemaFile(_schemaPath, Schemas.Sample, visitors));

        run.Diagnostics.Should().BeEmpty();
        run.GeneratedTypeNames.Should().Equal("Color");
    }

    [TestCase(null)]
    [TestCase("")]
    [TestCase("   ")]
    [TestCase(",")]
    public void Run_NoVisitorsMetadata_RunsEveryVisitor(string? visitors)
    {
        var withoutVisitors = GeneratorHarness.Run(new SchemaFile(_schemaPath, Schemas.Sample, visitors, "System"));
        var withAllVisitors = GeneratorHarness.Run(new SchemaFile(_schemaPath, Schemas.Sample, string.Join(", ", s_allVisitors), "System"));

        withoutVisitors.Source.Should().Be(withAllVisitors.Source);
    }

    [Test]
    public void Run_AdditionalNamespaces_AreImportedInDeclaredOrder()
    {
        var first = "Namespace" + _fixture.Create<Guid>().ToString("N");
        var second = "Namespace" + _fixture.Create<Guid>().ToString("N");

        var run = GeneratorHarness.Run(new SchemaFile(_schemaPath, "enum Color { RED }", AdditionalNamespaces: $"{first}, {second}"));

        run.Source.Should().StartWith($"// <auto-generated/>\nusing {first};\nusing {second};\n\n#nullable enable annotations\n");
    }

    [TestCase("System,System")]
    [TestCase(" System , System ")]
    [TestCase("System,,")]
    public void Run_AdditionalNamespacesWithDuplicatesWhitespaceOrEmptyEntries_ImportsEachNamespaceOnce(string additionalNamespaces)
    {
        var run = GeneratorHarness.Run(new SchemaFile(_schemaPath, "enum Color { RED }", AdditionalNamespaces: additionalNamespaces));

        run.Source.Should().StartWith("// <auto-generated/>\nusing System;\n\n#nullable enable annotations\n");
        run.CompilationDiagnostics.Should().BeEmpty();
    }

    [TestCase(null)]
    [TestCase("")]
    [TestCase("  ")]
    public void Run_NoAdditionalNamespaces_ImportsNothing(string? additionalNamespaces)
    {
        var run = GeneratorHarness.Run(new SchemaFile(_schemaPath, "enum Color { RED }", AdditionalNamespaces: additionalNamespaces));

        run.Source.Should().StartWith("// <auto-generated/>\n#nullable enable annotations\n");
        run.CompilationDiagnostics.Should().BeEmpty();
    }

    [Test]
    public void Run_SeveralSchemaFiles_GeneratesOneFileWithAllTypesAndDistinctNamespaces()
    {
        var run = GeneratorHarness.Run(
            new SchemaFile("/project/first.gql", "type First { id: ID! }", AdditionalNamespaces: "System"),
            new SchemaFile("/project/second.graphql", "type Second { when: DateTime! }", AdditionalNamespaces: "System, System.Collections.Generic"));

        run.GeneratedSources.Should().ContainSingle();
        run.GeneratedTypeNames.Should().Equal("First", "Second");
        run.Source.Should().StartWith("// <auto-generated/>\nusing System;\nusing System.Collections.Generic;\n\n");
        run.CompilationDiagnostics.Should().BeEmpty();
    }

    [Test]
    public void Run_SchemaWithoutGeneratableTypes_GeneratesEmptyPartialClass()
    {
        var run = GeneratorHarness.Run(new SchemaFile(_schemaPath, "scalar DateTime"));

        run.Diagnostics.Should().BeEmpty();
        run.GeneratedTypeNames.Should().BeEmpty();
        run.OutputCompilation.GetTypeByMetadataName("GraphQL.Tools.Generated").Should().NotBeNull();
    }

    [Test]
    public void Run_GeneratedClass_IsPublicAndPartial()
    {
        var run = GeneratorHarness.Run(new SchemaFile(_schemaPath, Schemas.Sample));

        var generated = run.OutputCompilation.GetTypeByMetadataName("GraphQL.Tools.Generated")!;

        generated.DeclaredAccessibility.Should().Be(Accessibility.Public);
        run.Source.Should().Contain("public partial class Generated");
    }

    [Test]
    public void Run_SchemaWithSyntaxError_ReportsInvalidSchemaAtErrorPosition()
    {
        var run = GeneratorHarness.Run(new SchemaFile(_schemaPath, "type Query {\n  name: String!\n  broken: \n}"));

        var diagnostic = run.Diagnostics.Should().ContainSingle().Subject;
        var position = diagnostic.Location.GetLineSpan();

        diagnostic.Id.Should().Be("GQLT001");
        diagnostic.Severity.Should().Be(DiagnosticSeverity.Error);
        diagnostic.GetMessage(CultureInfo.InvariantCulture).Should().StartWith("The GraphQL schema could not be parsed: ");
        position.Path.Should().Be(_schemaPath);
        position.StartLinePosition.Line.Should().Be(3);
        position.StartLinePosition.Character.Should().Be(0);
    }

    [Test]
    public void Run_SchemaWithSyntaxError_StillGeneratesTypesOfValidSchemas()
    {
        var run = GeneratorHarness.Run(
            new SchemaFile("/project/broken.gql", "type {"),
            new SchemaFile("/project/valid.gql", "enum Color { RED }"));

        run.Diagnostics.Should().ContainSingle().Which.Id.Should().Be("GQLT001");
        run.GeneratedTypeNames.Should().Equal("Color");
    }

    [Test]
    public void Run_UnknownVisitor_ReportsUnknownVisitorAndRunsKnownOnes()
    {
        var unknownVisitor = "Visitor" + _fixture.Create<Guid>().ToString("N");

        var run = GeneratorHarness.Run(new SchemaFile(_schemaPath, Schemas.Sample, $"Enum, {unknownVisitor}"));

        var diagnostic = run.Diagnostics.Should().ContainSingle().Subject;

        diagnostic.Id.Should().Be("GQLT002");
        diagnostic.Severity.Should().Be(DiagnosticSeverity.Error);
        diagnostic.GetMessage(CultureInfo.InvariantCulture).Should().Contain($"'{unknownVisitor}'");
        diagnostic.Location.GetLineSpan().Path.Should().Be(_schemaPath);
        run.GeneratedTypeNames.Should().Equal("Color");
    }

    [Test]
    public void Run_OnlyUnknownVisitors_ReportsEachAndGeneratesNoTypes()
    {
        var run = GeneratorHarness.Run(new SchemaFile(_schemaPath, Schemas.Sample, "Foo, Bar"));

        run.Diagnostics.Select(static diagnostic => diagnostic.Id).Should().Equal("GQLT002", "GQLT002");
        run.GeneratedTypeNames.Should().BeEmpty();
    }

    [TestCase("")]
    [TestCase("   \n\t ")]
    [TestCase(null)]
    public void Run_EmptySchema_ReportsEmptySchemaWarning(string? text)
    {
        var run = GeneratorHarness.Run(new SchemaFile(_schemaPath, text));

        var diagnostic = run.Diagnostics.Should().ContainSingle().Subject;

        diagnostic.Id.Should().Be("GQLT003");
        diagnostic.Severity.Should().Be(DiagnosticSeverity.Warning);
        diagnostic.GetMessage(CultureInfo.InvariantCulture).Should().Contain(_schemaPath);
        run.GeneratedTypeNames.Should().BeEmpty();
    }

    [Test]
    public void Run_UnrelatedCodeChange_ReusesCachedSchemaAndOutput()
    {
        var harness = GeneratorHarness.Create(new SchemaFile(_schemaPath, Schemas.Sample));
        harness.Run();

        harness.AddSyntaxTree("namespace Consumer; public class Unrelated;");
        var secondRun = harness.Run();

        secondRun.SchemaStepReasons.Should().OnlyContain(reason => reason == IncrementalStepRunReason.Cached);
        secondRun.OutputStepReasons.Should().OnlyContain(reason => reason == IncrementalStepRunReason.Cached);
    }

    [Test]
    public void Run_SchemaChangeThatKeepsTheSameTypes_ReusesCachedOutput()
    {
        var harness = GeneratorHarness.Create(new SchemaFile(_schemaPath, "type Product { name: String! }"));
        harness.Run();

        harness.ReplaceSchema(_schemaPath, "# a new comment\ntype Product {\n  name: String!\n}");
        var secondRun = harness.Run();

        secondRun.SchemaStepReasons.Should().OnlyContain(reason => reason == IncrementalStepRunReason.Unchanged);
        secondRun.OutputStepReasons.Should().OnlyContain(reason => reason == IncrementalStepRunReason.Cached);
    }

    [Test]
    public void Run_SchemaChangeThatAddsAField_RegeneratesOutput()
    {
        var harness = GeneratorHarness.Create(new SchemaFile(_schemaPath, "type Product { name: String! }"));
        harness.Run();

        harness.ReplaceSchema(_schemaPath, "type Product { name: String! price: Float! }");
        var secondRun = harness.Run();

        secondRun.SchemaStepReasons.Should().OnlyContain(reason => reason == IncrementalStepRunReason.Modified);
        secondRun.Source.Should().Contain("public float Price { get; set; }");
    }
}
