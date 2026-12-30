using System.Collections.Immutable;
using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Text;
using Moq;

namespace GraphQL.Tools.Tests.Infrastructure;

/// <summary>
/// Runs <see cref="GraphqlCodeGenerator"/> through the real Roslyn generator driver.
/// </summary>
internal sealed class GeneratorHarness
{
    private static readonly ImmutableArray<MetadataReference> s_references =
    [
        .. ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!)
            .Split(Path.PathSeparator)
            .Select(static path => MetadataReference.CreateFromFile(path)),
    ];

    private readonly Dictionary<string, AdditionalText> _additionalTexts = [];

    private GeneratorHarness(Compilation compilation, GeneratorDriver driver)
    {
        Compilation = compilation;
        Driver = driver;
    }

    public Compilation Compilation { get; private set; }

    public GeneratorDriver Driver { get; private set; }

    public static GeneratorHarness Create(params SchemaFile[] files)
    {
        var compilation = CSharpCompilation.Create(
            assemblyName: "Consumer",
            syntaxTrees: [CSharpSyntaxTree.ParseText("namespace Consumer; public class Marker;")],
            references: s_references,
            options: new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, nullableContextOptions: NullableContextOptions.Enable));

        var optionsProvider = new Mock<AnalyzerConfigOptionsProvider>();
        var noOptions = new Mock<AnalyzerConfigOptions>().Object;
        optionsProvider.SetupGet(provider => provider.GlobalOptions).Returns(noOptions);
        optionsProvider.Setup(provider => provider.GetOptions(It.IsAny<SyntaxTree>())).Returns(noOptions);
        optionsProvider.Setup(provider => provider.GetOptions(It.IsAny<AdditionalText>())).Returns(noOptions);

        var additionalTexts = new Dictionary<string, AdditionalText>();

        foreach (var file in files)
        {
            var additionalText = CreateAdditionalText(file.Path, file.Text);
            additionalTexts.Add(file.Path, additionalText);
            optionsProvider.Setup(provider => provider.GetOptions(additionalText)).Returns(CreateOptions(file));
        }

        var driver = CSharpGeneratorDriver.Create(
            generators: [new GraphqlCodeGenerator().AsSourceGenerator()],
            additionalTexts: additionalTexts.Values,
            parseOptions: (CSharpParseOptions)compilation.SyntaxTrees.First().Options,
            optionsProvider: optionsProvider.Object,
            driverOptions: new GeneratorDriverOptions(IncrementalGeneratorOutputKind.None, trackIncrementalGeneratorSteps: true));

        var harness = new GeneratorHarness(compilation, driver);

        foreach (var pair in additionalTexts)
        {
            harness._additionalTexts.Add(pair.Key, pair.Value);
        }

        return harness;
    }

    /// <summary>Creates the harness and runs the generator once.</summary>
    public static GeneratorRun Run(params SchemaFile[] files) => Create(files).Run();

    public GeneratorRun Run()
    {
        Driver = Driver.RunGeneratorsAndUpdateCompilation(Compilation, out var outputCompilation, out _);

        return new GeneratorRun(Driver.GetRunResult().Results.Single(), outputCompilation);
    }

    /// <summary>Adds an unrelated C# file to the compilation, like a user typing in another document.</summary>
    public void AddSyntaxTree(string source) =>
        Compilation = Compilation.AddSyntaxTrees(CSharpSyntaxTree.ParseText(source, (CSharpParseOptions)Compilation.SyntaxTrees.First().Options));

    /// <summary>Replaces the content of a schema file, like a user saving it.</summary>
    public void ReplaceSchema(string path, string text)
    {
        var replacement = CreateAdditionalText(path, text);
        Driver = Driver.ReplaceAdditionalText(_additionalTexts[path], replacement);
        _additionalTexts[path] = replacement;
    }

    private static AdditionalText CreateAdditionalText(string path, string? text)
    {
        var additionalText = new Mock<AdditionalText>();
        additionalText.SetupGet(file => file.Path).Returns(path);
        additionalText
            .Setup(file => file.GetText(It.IsAny<CancellationToken>()))
            .Returns(text is null ? null : SourceText.From(text, Encoding.UTF8));

        return additionalText.Object;
    }

    private static AnalyzerConfigOptions CreateOptions(SchemaFile file)
    {
        var options = new Mock<AnalyzerConfigOptions>();

        // MSBuild writes every CompilerVisibleItemMetadata key, with an empty value when the metadata is not set.
        var visitors = file.Visitors ?? string.Empty;
        var additionalNamespaces = file.AdditionalNamespaces ?? string.Empty;
        options.Setup(config => config.TryGetValue(GenerationOptions.VisitorsKey, out visitors)).Returns(true);
        options.Setup(config => config.TryGetValue(GenerationOptions.AdditionalNamespacesKey, out additionalNamespaces)).Returns(true);

        return options.Object;
    }
}

/// <summary>
/// The outcome of one generator run.
/// </summary>
internal sealed record GeneratorRun(GeneratorRunResult Result, Compilation OutputCompilation)
{
    public ImmutableArray<Diagnostic> Diagnostics => Result.Diagnostics;

    public ImmutableArray<GeneratedSourceResult> GeneratedSources => Result.GeneratedSources;

    /// <summary>The text of the single generated file.</summary>
    public string Source => GeneratedSources.Single().SourceText.ToString();

    /// <summary>Errors and warnings of the consumer compilation including the generated file.</summary>
    public IEnumerable<Diagnostic> CompilationDiagnostics =>
        OutputCompilation.GetDiagnostics().Where(static diagnostic => diagnostic.Severity >= DiagnosticSeverity.Warning);

    /// <summary>The names of the types nested in <c>GraphQL.Tools.Generated</c>.</summary>
    public IEnumerable<string> GeneratedTypeNames =>
        OutputCompilation.GetTypeByMetadataName("GraphQL.Tools.Generated")?.GetTypeMembers().Select(static type => type.Name) ?? [];

    public IEnumerable<IncrementalStepRunReason> SchemaStepReasons =>
        Result.TrackedSteps[GraphqlCodeGenerator.SchemasTrackingName]
            .SelectMany(static step => step.Outputs)
            .Select(static output => output.Reason);

    public IEnumerable<IncrementalStepRunReason> OutputStepReasons =>
        Result.TrackedOutputSteps
            .SelectMany(static steps => steps.Value)
            .SelectMany(static step => step.Outputs)
            .Select(static output => output.Reason);
}
