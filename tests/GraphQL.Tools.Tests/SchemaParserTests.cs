using AutoFixture;
using GraphQL.Tools.Model;
using GraphQL.Tools.Parsing;
using Microsoft.CodeAnalysis.Text;

namespace GraphQL.Tools.Tests;

[TestFixture]
internal sealed class SchemaParserTests
{
    private Fixture _fixture = null!;
    private string _path = null!;

    [SetUp]
    public void SetUp()
    {
        _fixture = new Fixture();
        _path = $"/project/{_fixture.Create<Guid>():N}.graphql";
    }

    [TestCase("Int", "int", false, true)]
    [TestCase("Int!", "int", false, false)]
    [TestCase("[Int]", "int", true, true)]
    [TestCase("[Int]!", "int", true, false)]
    [TestCase("[Int!]", "int", true, true)]
    [TestCase("[Int!]!", "int", true, false)]
    [TestCase("[[Int]]", "int", true, true)]
    [TestCase("[[Int!]!]!", "int", true, false)]
    [TestCase("Product", "Product", false, true)]
    [TestCase("[Product!]!", "Product", true, false)]
    public void Parse_FieldType_MapsNullabilityAndLists(string graphqlType, string expectedType, bool expectedIsArray, bool expectedIsNullable)
    {
        var type = ParseSingle<ClassModel>($"type Owner {{ field: {graphqlType} }}");

        type.Properties.Should().Equal(new PropertyModel("Field", expectedType, expectedIsArray, expectedIsNullable));
    }

    [TestCase("Int", "int")]
    [TestCase("Float", "float")]
    [TestCase("String", "string")]
    [TestCase("Boolean", "bool")]
    [TestCase("ID", "Guid")]
    [TestCase("DateTime", "DateTime")]
    [TestCase("int", "@int")]
    [TestCase("id", "id")]
    public void Parse_NamedType_MapsBuiltInScalarsAndKeepsOtherNames(string graphqlType, string expectedType)
    {
        var type = ParseSingle<ClassModel>($"type Owner {{ field: {graphqlType}! }}");

        type.Properties.Single().Type.Should().Be(expectedType);
    }

    [TestCase("name", "Name")]
    [TestCase("firstName", "FirstName")]
    [TestCase("first_name", "First_name")]
    [TestCase("_hidden", "_hidden")]
    [TestCase("AlreadyPascal", "AlreadyPascal")]
    [TestCase("URL", "URL")]
    [TestCase("x", "X")]
    public void Parse_FieldName_UpperCasesOnlyTheFirstCharacter(string fieldName, string expectedPropertyName)
    {
        var type = ParseSingle<ClassModel>($"type Owner {{ {fieldName}: Int }}");

        type.Properties.Single().Name.Should().Be(expectedPropertyName);
    }

    [Test]
    public void Parse_ObjectType_BecomesClassWithPropertiesInSchemaOrder()
    {
        var type = ParseSingle<ClassModel>("type Product { id: ID! name: String price: Float! }");

        type.Name.Should().Be("Product");
        type.Interfaces.Should().BeEmpty();
        type.Properties.Should().Equal(
            new PropertyModel("Id", "Guid", false, false),
            new PropertyModel("Name", "string", false, true),
            new PropertyModel("Price", "float", false, false));
    }

    [TestCase("type Person implements Node { id: ID! }", new[] { "Node" })]
    [TestCase("type Person implements Node & Named { id: ID! }", new[] { "Node", "Named" })]
    [TestCase("type Person implements & Node & Named { id: ID! }", new[] { "Node", "Named" })]
    public void Parse_ObjectTypeImplementingInterfaces_ListsInterfacesInSchemaOrder(string schema, string[] expectedInterfaces)
    {
        var type = ParseSingle<ClassModel>(schema, VisitorKinds.Class);

        type.Interfaces.Should().Equal(expectedInterfaces);
    }

    [Test]
    public void Parse_Interface_BecomesInterfaceModel()
    {
        var type = ParseSingle<InterfaceModel>("interface Character { id: Int! name: String }");

        type.Should().Be(new InterfaceModel(
            "Character",
            [new PropertyModel("Id", "int", false, false), new PropertyModel("Name", "string", false, true)]));
    }

    [Test]
    public void Parse_Enum_BecomesEnumModelWithValuesInSchemaOrder()
    {
        var type = ParseSingle<EnumModel>("enum Color { RED GREEN @deprecated blue }");

        type.Should().Be(new EnumModel("Color", ["RED", "GREEN", "blue"]));
    }

    [Test]
    public void Parse_Union_BecomesClassWithNullablePropertyPerMember()
    {
        var type = ParseSingle<ClassModel>("union Identity = EmailIdentity | phoneIdentity", VisitorKinds.Union);

        type.Should().Be(new ClassModel(
            "Identity",
            [],
            [new PropertyModel("EmailIdentity", "EmailIdentity", false, true), new PropertyModel("PhoneIdentity", "phoneIdentity", false, true)]));
    }

    [Test]
    public void Parse_UnionDeclaredAfterItsMemberTypes_IsGenerated()
    {
        var types = Parse("type Cat { name: String! } type Dog { name: String! } union Pet = Cat | Dog");

        types.Select(static type => type.Name).Should().Equal("Cat", "Dog", "Pet");
        types[2].Should().BeOfType<ClassModel>().Which.Properties.Select(static property => property.Name).Should().Equal("Cat", "Dog");
    }

    [Test]
    public void Parse_FieldWithArguments_BecomesArgumentsClass()
    {
        var types = Parse("type Query { find_orders(first: Int!, after: ID, tags: [String!]): Int }", VisitorKinds.Argument);

        types.Should().Equal(new ClassModel(
            "Query_Find_orders_Arguments",
            [],
            [
                new PropertyModel("First", "int", false, false),
                new PropertyModel("After", "Guid", false, true),
                new PropertyModel("Tags", "string", true, true),
            ]));
    }

    [Test]
    public void Parse_ArgumentWithDefaultValue_IsStillNullableUnlessMarkedNonNull()
    {
        var type = ParseSingle<ClassModel>("type Query { find(limit: Int = 10, strict: Boolean! = false): Int }", VisitorKinds.Argument);

        type.Properties.Should().Equal(
            new PropertyModel("Limit", "int", false, true),
            new PropertyModel("Strict", "bool", false, false));
    }

    [Test]
    public void Parse_FieldsWithoutArguments_ProduceNoArgumentsClass()
    {
        var types = Parse("type Query { first: Int second: String }", VisitorKinds.Argument);

        types.Should().BeEmpty();
    }

    [Test]
    public void Parse_InterfaceFieldWithArguments_ProducesNoArgumentsClass()
    {
        var types = Parse("interface Named { aliases(first: Int): [String!] }", VisitorKinds.Argument);

        types.Should().BeEmpty();
    }

    [Test]
    public void Parse_AllVisitors_OrdersTypesBySchemaPositionWithArgumentClassesLast()
    {
        var types = Parse(
            """
            type Query { item(id: ID!): Item list(first: Int): [Item] }
            enum Status { ACTIVE }
            interface Node { id: ID! }
            union SearchResult = Item
            type Item implements Node { id: ID! rename(name: String!): Item }
            """);

        types.Select(static type => type.Name).Should().Equal(
            "Query", "Status", "Node", "SearchResult", "Item", "Query_Item_Arguments", "Query_List_Arguments", "Item_Rename_Arguments");
    }

    [Test]
    public void Parse_ObjectTypeExtension_IsMergedIntoTheType()
    {
        var types = Parse(
            """
            type Query { first: Int! }
            type Product { id: ID! }
            extend type Query implements Node { second(limit: Int): [Product!]! }
            """);

        types.Should().Equal(
            new ClassModel("Query", ["Node"], [new PropertyModel("First", "int", false, false), new PropertyModel("Second", "Product", true, false)]),
            new ClassModel("Product", [], [new PropertyModel("Id", "Guid", false, false)]),
            new ClassModel("Query_Second_Arguments", [], [new PropertyModel("Limit", "int", false, true)]));
    }

    [Test]
    public void Parse_ObjectTypeExtensionWithoutDefinition_BecomesClass()
    {
        var type = ParseSingle<ClassModel>("extend type Query { more: Int }");

        type.Should().Be(new ClassModel("Query", [], [new PropertyModel("More", "int", false, true)]));
    }

    [Test]
    public void Parse_InterfaceEnumAndUnionExtensions_AreMergedIntoTheirTypes()
    {
        var types = Parse(
            """
            interface Node { id: ID! }
            enum Color { RED }
            union Pet = Cat
            extend interface Node { createdAt: String }
            extend enum Color { BLUE }
            extend union Pet = Dog
            """);

        types.Should().Equal(
            new InterfaceModel("Node", [new PropertyModel("Id", "Guid", false, false), new PropertyModel("CreatedAt", "string", false, true)]),
            new EnumModel("Color", ["RED", "BLUE"]),
            new ClassModel("Pet", [], [new PropertyModel("Cat", "Cat", false, true), new PropertyModel("Dog", "Dog", false, true)]));
    }

    [TestCase("input UserInput { name: String! }")]
    [TestCase("scalar DateTime")]
    [TestCase("directive @owner(name: String!) on OBJECT")]
    [TestCase("schema { query: Query }")]
    [TestCase("extend input UserInput { age: Int }")]
    [TestCase("query { me { name } }")]
    public void Parse_DefinitionWithoutCSharpCounterpart_ProducesNoTypes(string schema)
    {
        var types = Parse(schema);

        types.Should().BeEmpty();
    }

    [Test]
    public void Parse_DescriptionsCommentsAndDirectives_DoNotChangeTheTypes()
    {
        const string Plain = "type Event { startsAt: DateTime! title: String! }";
        const string Decorated =
            """"
            """
            A calendar event.
            """
            type Event @owner(name: "calendar") {
              "When it starts."
              startsAt: DateTime!
              # a plain comment
              title: String! @deprecated(reason: "use name")
            }
            """";

        Parse(Decorated).Should().Equal(Parse(Plain));
    }

    [TestCase(VisitorKinds.Class, new[] { "Human" })]
    [TestCase(VisitorKinds.Interface, new[] { "Character" })]
    [TestCase(VisitorKinds.Enum, new[] { "Color" })]
    [TestCase(VisitorKinds.Union, new[] { "Identity" })]
    [TestCase(VisitorKinds.Argument, new[] { "Human_Friends_Arguments" })]
    [TestCase(VisitorKinds.None, new string[0])]
    [TestCase(VisitorKinds.Class | VisitorKinds.Enum, new[] { "Human", "Color" })]
    public void Parse_Visitors_SelectWhichTypesAreExtracted(VisitorKinds visitors, string[] expectedTypes)
    {
        var types = Parse(
            """
            interface Character { id: Int! }
            type Human implements Character { id: Int! friends(first: Int): [Human] }
            enum Color { RED }
            union Identity = Human
            """,
            visitors);

        types.Select(static type => type.Name).Should().Equal(expectedTypes);
    }

    [Test]
    public void Parse_NamesThatAreCSharpKeywords_AreEscaped()
    {
        var types = Parse(
            """
            type class implements object { value: event }
            enum event { default in OUT }
            union object = class
            """,
            VisitorKinds.Class | VisitorKinds.Enum | VisitorKinds.Union);

        types.Should().Equal(
            new ClassModel("@class", ["@object"], [new PropertyModel("Value", "@event", false, true)]),
            new EnumModel("@event", ["@default", "@in", "OUT"]),
            new ClassModel("@object", [], [new PropertyModel("Class", "@class", false, true)]));
    }

    [Test]
    public void Parse_ValidSchema_KeepsPathAndNamespacesAndReportsNoDiagnostics()
    {
        var additionalNamespace = "Namespace" + _fixture.Create<Guid>().ToString("N");
        var options = new GenerationOptions(VisitorKinds.All, [additionalNamespace], []);

        var model = SchemaParser.Parse(_path, SourceText.From("enum Color { RED }"), options);

        model.Path.Should().Be(_path);
        model.AdditionalNamespaces.Should().Equal(additionalNamespace);
        model.Diagnostics.Should().BeEmpty();
    }

    [Test]
    public void Parse_SameSchemaTwice_ProducesEqualModels()
    {
        var first = SchemaParser.Parse(_path, SourceText.From("type Product { id: ID! } enum Color { RED }"), GenerationOptions.Default);
        var second = SchemaParser.Parse(_path, SourceText.From("type Product {\n  id: ID!\n}\n\nenum Color {\n  RED\n}"), GenerationOptions.Default);

        second.Should().Be(first);
        second.GetHashCode().Should().Be(first.GetHashCode());
    }

    [TestCase("type Query {", 0, 12)]
    [TestCase("type Query {\n  name String\n}", 1, 7)]
    [TestCase("type Query { name: String! }\n\n???", 2, 0)]
    public void Parse_SyntaxError_ReportsInvalidSchemaAtErrorPosition(string schema, int expectedLine, int expectedColumn)
    {
        var model = SchemaParser.Parse(_path, SourceText.From(schema), GenerationOptions.Default);

        var diagnostic = model.Diagnostics.Should().ContainSingle().Subject;

        diagnostic.Descriptor.Id.Should().Be("GQLT001");
        diagnostic.FilePath.Should().Be(_path);
        diagnostic.LineSpan.Start.Should().Be(new LinePosition(expectedLine, expectedColumn));
        diagnostic.MessageArgument.Should().NotBeNullOrWhiteSpace();
        model.Types.Should().BeEmpty();
    }

    [TestCase("")]
    [TestCase("  \r\n\t")]
    public void Parse_EmptyText_ReportsEmptySchema(string schema)
    {
        var model = SchemaParser.Parse(_path, SourceText.From(schema), GenerationOptions.Default);

        model.Diagnostics.Should().ContainSingle().Which.Descriptor.Id.Should().Be("GQLT003");
        model.Types.Should().BeEmpty();
    }

    [Test]
    public void Parse_MissingText_ReportsEmptySchema()
    {
        var model = SchemaParser.Parse(_path, text: null, GenerationOptions.Default);

        model.Diagnostics.Should().ContainSingle().Which.Descriptor.Id.Should().Be("GQLT003");
    }

    [Test]
    public void Parse_UnknownVisitors_ReportsOneDiagnosticPerNameAndStillExtractsTypes()
    {
        var options = new GenerationOptions(VisitorKinds.Enum, [], ["Foo", "Bar"]);

        var model = SchemaParser.Parse(_path, SourceText.From("enum Color { RED }"), options);

        model.Diagnostics.Select(static diagnostic => (diagnostic.Descriptor.Id, diagnostic.MessageArgument))
            .Should().Equal(("GQLT002", "Foo"), ("GQLT002", "Bar"));
        model.Types.Should().ContainSingle().Which.Name.Should().Be("Color");
    }

    private EquatableArray<TypeModel> Parse(string schema, VisitorKinds visitors = VisitorKinds.All) =>
        SchemaParser.Parse(_path, SourceText.From(schema), new GenerationOptions(visitors, [], [])).Types;

    private T ParseSingle<T>(string schema, VisitorKinds visitors = VisitorKinds.All)
        where T : TypeModel
        => Parse(schema, visitors).Should().ContainSingle().Which.Should().BeOfType<T>().Subject;
}
