using GraphQL.Tools.Parsing;

namespace GraphQL.Tools.Tests;

[TestFixture]
internal sealed class NamingTests
{
    [TestCase("name", "Name")]
    [TestCase("Name", "Name")]
    [TestCase("n", "N")]
    [TestCase("first_name", "First_name")]
    [TestCase("_name", "_name")]
    [TestCase("1st", "1st")]
    [TestCase("éclair", "Éclair")]
    [TestCase("", "")]
    [TestCase("  ", "")]
    public void ToPascalCase_UpperCasesFirstCharacter(string name, string expected)
    {
        name.ToPascalCase().Should().Be(expected);
    }

    [TestCase("class", "@class")]
    [TestCase("event", "@event")]
    [TestCase("default", "@default")]
    [TestCase("int", "@int")]
    [TestCase("Class", "Class")]
    [TestCase("record", "record")]
    [TestCase("var", "var")]
    [TestCase("value", "value")]
    [TestCase("Product", "Product")]
    public void EscapeKeyword_PrefixesOnlyReservedKeywords(string name, string expected)
    {
        name.EscapeKeyword().Should().Be(expected);
    }

    [TestCase("Int", "int")]
    [TestCase("Float", "float")]
    [TestCase("String", "string")]
    [TestCase("Boolean", "bool")]
    [TestCase("ID", "Guid")]
    [TestCase("Id", "Id")]
    [TestCase("string", "@string")]
    [TestCase("DateTime", "DateTime")]
    [TestCase("Product", "Product")]
    public void ToClrTypeName_MapsBuiltInScalars(string name, string expected)
    {
        name.ToClrTypeName().Should().Be(expected);
    }
}
