using System.Text;
using GraphQL.Tools.Model;
using GraphQL.Tools.Parsing;
using Microsoft.CodeAnalysis.Text;

namespace GraphQL.Tools.Tests;

/// <summary>
/// Compares the current generator with the output recorded from GraphQL.Tools 1.x (see Baseline/README.md).
/// </summary>
[TestFixture]
internal sealed class BaselineParityTests
{
    private const string KnownCrashMarker = "ERROR ";

    private static readonly (string Name, VisitorKinds Kind)[] s_visitors =
    [
        ("Class", VisitorKinds.Class),
        ("Interface", VisitorKinds.Interface),
        ("Enum", VisitorKinds.Enum),
        ("Union", VisitorKinds.Union),
        ("Argument", VisitorKinds.Argument),
    ];

    private static string BaselineDirectory => Path.Combine(AppContext.BaseDirectory, "Baseline");

    private static IEnumerable<TestCaseData> Cases() =>
        from schemaPath in Directory.GetFiles(Path.Combine(BaselineDirectory, "Schemas"), "*.graphql").Order(StringComparer.Ordinal)
        let name = Path.GetFileNameWithoutExtension(schemaPath)
        from visitor in s_visitors
        select new TestCaseData(name, visitor.Name, visitor.Kind).SetArgDisplayNames(name, visitor.Name);

    [Test]
    public void Baseline_ContainsSchemas()
    {
        Cases().Should().HaveCount(8 * s_visitors.Length);
    }

    [TestCaseSource(nameof(Cases))]
    public void Parse_BaselineSchema_ProducesSameTypesAsVersion1(string schemaName, string visitorName, VisitorKinds visitor)
    {
        var schema = File.ReadAllText(Path.Combine(BaselineDirectory, "Schemas", schemaName + ".graphql"));
        var expected = ReadExpectedSection(schemaName, visitorName);

        var model = SchemaParser.Parse(schemaName, SourceText.From(schema), new GenerationOptions(visitor, [], []));
        var actual = Describe(model.Types);

        model.Diagnostics.Should().BeEmpty();

        if (expected.StartsWith(KnownCrashMarker, StringComparison.Ordinal))
        {
            // Version 1 crashed here; the current generator has to produce types instead.
            actual.Should().NotBeEmpty();
        }
        else
        {
            actual.Should().Be(expected);
        }
    }

    private static string ReadExpectedSection(string schemaName, string visitorName)
    {
        var expected = File.ReadAllText(Path.Combine(BaselineDirectory, "Expected", schemaName + ".txt")).ReplaceLineEndings("\n");
        var header = $"## {visitorName}\n";
        var start = expected.IndexOf(header, StringComparison.Ordinal) + header.Length;
        var end = expected.IndexOf("## ", start, StringComparison.Ordinal);

        return end < 0 ? expected[start..] : expected[start..end];
    }

    /// <summary>Writes the types in the format of the baseline files: sorted by name, members in declaration order.</summary>
    private static string Describe(EquatableArray<TypeModel> types)
    {
        var builder = new StringBuilder();

        foreach (var type in types.OrderBy(static type => type.Name, StringComparer.Ordinal))
        {
            switch (type)
            {
                case ClassModel @class:
                    builder.Append("class ").Append(@class.Name);
                    builder.Append(@class.Interfaces.Count > 0 ? " : " + string.Join(", ", @class.Interfaces) : string.Empty).Append('\n');
                    AppendProperties(builder, @class.Properties);
                    break;
                case InterfaceModel @interface:
                    builder.Append("interface ").Append(@interface.Name).Append('\n');
                    AppendProperties(builder, @interface.Properties);
                    break;
                case EnumModel @enum:
                    builder.Append("enum ").Append(@enum.Name).Append('\n');

                    foreach (var value in @enum.Values)
                    {
                        builder.Append("  ").Append(value).Append('\n');
                    }

                    break;
            }
        }

        return builder.ToString();
    }

    private static void AppendProperties(StringBuilder builder, EquatableArray<PropertyModel> properties)
    {
        foreach (var property in properties)
        {
            builder
                .Append("  public ")
                .Append(property.Type)
                .Append(property.IsArray ? "[]" : string.Empty)
                .Append(property.IsNullable ? "?" : string.Empty)
                .Append(' ')
                .Append(property.Name)
                .Append(" { get; set; }\n");
        }
    }
}
