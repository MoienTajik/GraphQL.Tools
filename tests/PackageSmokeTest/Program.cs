using GraphQL.Tools;

// Compiles only when every visitor produced its types with the expected members and nullability.
var simple = new Generated.Simple { Bool = true, Int32 = 1, Float = 3.5F, Double = 1.234F, String = "Hello World!" };
Generated.Character human = new Generated.Human { Id = 1, Name = "Luke", TotalCredits = null };
Generated.Character droid = new Generated.Droid { Id = 2, Name = "R2-D2", PrimaryFunction = null };
var identity = new Generated.Identity { EmailIdentity = new Generated.EmailIdentity { Value = "luke@example.com" }, PhoneNumberIdentity = null };
var query = new Generated.Query { GetSimple = simple, Simple = simple, Simples = [simple], NullableSimples = null, Identity = identity };
var arguments = new Generated.Query_GetSimple_Arguments { Name = "simple" };
var order = new Generated.Order
{
    Id = Guid.NewGuid(),
    Lines = [new Generated.OrderLine { Sku = "X-1", Quantity = 2 }],
    Status = Generated.OrderStatus.OPEN,
    Note = null,
};
var cancel = new Generated.Mutation_CancelOrder_Arguments { Id = order.Id, Reason = null };

string[] expectedTypes =
[
    "Character", "Color", "Droid", "EmailIdentity", "Human", "Identity", "Mutation", "Mutation_CancelOrder_Arguments",
    "Order", "OrderLine", "OrderStatus", "PhoneNumberIdentity", "Query", "Query_GetSimple_Arguments", "Simple",
];
var actualTypes = typeof(Generated).GetNestedTypes().Select(static type => type.Name).Order(StringComparer.Ordinal).ToArray();

if (!actualTypes.SequenceEqual(expectedTypes))
{
    Console.Error.WriteLine($"Unexpected generated types: {string.Join(", ", actualTypes)}");
    return 1;
}

Console.WriteLine($"{simple.Bool}, {simple.Int32}, {simple.Float}, {simple.Double}, {simple.String}");
Console.WriteLine($"{human.Name}, {droid.Name}, {Generated.Color.GREEN}, {query.Simples.Length}, {arguments.Name}, {cancel.Id == order.Id}");
Console.WriteLine($"Package smoke test passed on .NET {Environment.Version} with {actualTypes.Length} generated types.");

return 0;
