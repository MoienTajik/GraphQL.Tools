using AutoFixture;
using Microsoft.CodeAnalysis.Diagnostics;
using Moq;

namespace GraphQL.Tools.Tests;

[TestFixture]
internal sealed class GenerationOptionsTests
{
    private Fixture _fixture = null!;

    [SetUp]
    public void SetUp() => _fixture = new Fixture();

    [TestCase("Class", VisitorKinds.Class)]
    [TestCase("Interface", VisitorKinds.Interface)]
    [TestCase("Enum", VisitorKinds.Enum)]
    [TestCase("Union", VisitorKinds.Union)]
    [TestCase("Argument", VisitorKinds.Argument)]
    [TestCase("class", VisitorKinds.Class)]
    [TestCase("ARGUMENT", VisitorKinds.Argument)]
    [TestCase(" Union ", VisitorKinds.Union)]
    [TestCase("Class, Interface", VisitorKinds.Class | VisitorKinds.Interface)]
    [TestCase("Class,Class", VisitorKinds.Class)]
    [TestCase("Class, Interface, Enum, Union, Argument", VisitorKinds.All)]
    public void Parse_KnownVisitors_AreCombined(string visitors, VisitorKinds expected)
    {
        var options = GenerationOptions.Parse(visitors, commaSeparatedNamespaces: null);

        options.Visitors.Should().Be(expected);
        options.UnknownVisitors.Should().BeEmpty();
    }

    [TestCase(null)]
    [TestCase("")]
    [TestCase("  ")]
    [TestCase(",")]
    [TestCase(" , , ")]
    public void Parse_NoVisitors_EnablesAllVisitors(string? visitors)
    {
        var options = GenerationOptions.Parse(visitors, commaSeparatedNamespaces: null);

        options.Visitors.Should().Be(VisitorKinds.All);
        options.UnknownVisitors.Should().BeEmpty();
    }

    [TestCase("Foo", VisitorKinds.None, new[] { "Foo" })]
    [TestCase("Enum, Foo", VisitorKinds.Enum, new[] { "Foo" })]
    [TestCase("ClassVisitor, Enum, Bar", VisitorKinds.Enum, new[] { "ClassVisitor", "Bar" })]
    [TestCase("All", VisitorKinds.None, new[] { "All" })]
    [TestCase("None", VisitorKinds.None, new[] { "None" })]
    [TestCase("1", VisitorKinds.None, new[] { "1" })]
    public void Parse_UnknownVisitors_AreCollectedAndDoNotEnableAnything(string visitors, VisitorKinds expected, string[] expectedUnknown)
    {
        var options = GenerationOptions.Parse(visitors, commaSeparatedNamespaces: null);

        options.Visitors.Should().Be(expected);
        options.UnknownVisitors.Should().Equal(expectedUnknown);
    }

    [TestCase(null, new string[0])]
    [TestCase("", new string[0])]
    [TestCase(" , ", new string[0])]
    [TestCase("System", new[] { "System" })]
    [TestCase("System, System.Linq", new[] { "System", "System.Linq" })]
    [TestCase(" System ,System.Linq,, System ", new[] { "System", "System.Linq" })]
    public void Parse_Namespaces_AreTrimmedAndDistinct(string? namespaces, string[] expected)
    {
        var options = GenerationOptions.Parse(commaSeparatedVisitors: null, namespaces);

        options.AdditionalNamespaces.Should().Equal(expected);
    }

    [Test]
    public void Parse_SameInput_ProducesEqualOptions()
    {
        var first = GenerationOptions.Parse("Class, Foo", "System, System.Linq");
        var second = GenerationOptions.Parse("Class, Foo", "System, System.Linq");

        second.Should().Be(first);
        second.GetHashCode().Should().Be(first.GetHashCode());
    }

    [Test]
    public void Default_EnablesAllVisitorsWithoutNamespaces()
    {
        GenerationOptions.Default.Should().Be(new GenerationOptions(VisitorKinds.All, [], []));
    }

    [Test]
    public void From_ReadsVisitorsAndNamespacesFromItemMetadata()
    {
        var visitors = "Enum";
        var namespaces = "Namespace" + _fixture.Create<Guid>().ToString("N");
        var config = new Mock<AnalyzerConfigOptions>();
        config.Setup(options => options.TryGetValue("build_metadata.GraphQL.Visitors", out visitors)).Returns(true);
        config.Setup(options => options.TryGetValue("build_metadata.GraphQL.AdditionalNamespaces", out namespaces)).Returns(true);

        var options = GenerationOptions.From(config.Object);

        options.Should().Be(new GenerationOptions(VisitorKinds.Enum, [namespaces], []));
    }

    [Test]
    public void From_MissingItemMetadata_ReturnsDefaults()
    {
        var config = new Mock<AnalyzerConfigOptions>();

        var options = GenerationOptions.From(config.Object);

        options.Should().Be(GenerationOptions.Default);
        config.Verify(options => options.TryGetValue(It.IsAny<string>(), out It.Ref<string?>.IsAny), Times.Exactly(2));
    }
}
