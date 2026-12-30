using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Text;

namespace GraphQL.Tools.Diagnostics;

/// <summary>
/// A diagnostic in an equatable form, so it can flow through the incremental pipeline.
/// </summary>
internal sealed record DiagnosticInfo(
    DiagnosticDescriptor Descriptor,
    string FilePath,
    TextSpan TextSpan,
    LinePositionSpan LineSpan,
    string MessageArgument)
{
    public Diagnostic ToDiagnostic() =>
        Diagnostic.Create(Descriptor, Location.Create(FilePath, TextSpan, LineSpan), MessageArgument);
}
