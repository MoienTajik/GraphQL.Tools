using System.Text;
using GraphQL.Tools.Emit;
using GraphQL.Tools.Parsing;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Text;

namespace GraphQL.Tools;

/// <summary>
/// Turns the GraphQL schema files of a project (<c>.gql</c> and <c>.graphql</c>) into C# classes, interfaces and enums.
/// </summary>
[Generator(LanguageNames.CSharp)]
internal sealed class GraphqlCodeGenerator : IIncrementalGenerator
{
    public const string HintName = "GraphQL.Tools.g.cs";

    /// <summary>The name of the pipeline step that holds one parsed model per schema file.</summary>
    public const string SchemasTrackingName = "Schemas";

    private static readonly string[] s_schemaExtensions = [".gql", ".graphql"];

    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        var schemas = context.AdditionalTextsProvider
            .Where(static file => IsSchemaFile(file.Path))
            .Combine(context.AnalyzerConfigOptionsProvider)
            .Select(static (input, cancellationToken) =>
            {
                var (file, optionsProvider) = input;
                var options = GenerationOptions.From(optionsProvider.GetOptions(file));

                return SchemaParser.Parse(file.Path, file.GetText(cancellationToken), options);
            })
            .WithTrackingName(SchemasTrackingName);

        context.RegisterSourceOutput(schemas.Collect(), static (context, schemas) =>
        {
            if (schemas.IsEmpty)
            {
                return;
            }

            foreach (var diagnostic in schemas.SelectMany(static schema => schema.Diagnostics))
            {
                context.ReportDiagnostic(diagnostic.ToDiagnostic());
            }

            context.AddSource(HintName, SourceText.From(SourceWriter.Write(schemas), Encoding.UTF8));
        });
    }

    private static bool IsSchemaFile(string path) =>
        s_schemaExtensions.Any(extension => path.EndsWith(extension, StringComparison.OrdinalIgnoreCase));
}
