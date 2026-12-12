using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Visibeam.Architecture.Tests;

internal sealed class SourceFile(string path, string text)
{
    private readonly SyntaxNode _root = CSharpSyntaxTree.ParseText(text, new CSharpParseOptions(LanguageVersion.Preview)).GetRoot();

    public static IEnumerable<SourceFile> All() =>
        RepositoryLayout.FilesWithExtension(".cs").Select(static file => new SourceFile(RepositoryLayout.Relative(file), File.ReadAllText(file)));

    public IEnumerable<string> Comments() =>
        _root.DescendantTrivia(descendIntoTrivia: true).Where(IsCommentOrRegion).Select(trivia => At(trivia.GetLocation()));

    public bool HasSeveralTopLevelTypes() =>
        _root.DescendantNodes(static node => node is CompilationUnitSyntax or BaseNamespaceDeclarationSyntax)
            .Count(static node => node is BaseTypeDeclarationSyntax or DelegateDeclarationSyntax) > 1;

    public IEnumerable<string> MethodsLongerThan(int lines) =>
        _root.DescendantNodes()
            .Where(static node => node is BaseMethodDeclarationSyntax or LocalFunctionStatementSyntax or AccessorDeclarationSyntax)
            .Where(node => LineCount(node) > lines)
            .Select(node => $"{At(node.GetLocation())} has {LineCount(node)} lines");

    public IEnumerable<string> MemberAccesses(IReadOnlyCollection<string> forbidden) =>
        _root.DescendantNodes().OfType<MemberAccessExpressionSyntax>()
            .Where(access => forbidden.Contains(access.ToString()))
            .Select(access => $"{At(access.GetLocation())} uses {access}");

    public IEnumerable<string> MutableStaticFields() =>
        _root.DescendantNodes().OfType<FieldDeclarationSyntax>()
            .Where(static field => field.Modifiers.Any(SyntaxKind.StaticKeyword) && !field.Modifiers.Any(SyntaxKind.ReadOnlyKeyword))
            .Select(field => At(field.GetLocation()));

    public override string ToString() => path;

    private static bool IsCommentOrRegion(SyntaxTrivia trivia) => trivia.Kind() is
        SyntaxKind.SingleLineCommentTrivia or SyntaxKind.MultiLineCommentTrivia
        or SyntaxKind.SingleLineDocumentationCommentTrivia or SyntaxKind.MultiLineDocumentationCommentTrivia
        or SyntaxKind.RegionDirectiveTrivia or SyntaxKind.EndRegionDirectiveTrivia;

    private static int LineCount(SyntaxNode node)
    {
        var span = node.GetLocation().GetLineSpan();
        return span.EndLinePosition.Line - span.StartLinePosition.Line + 1;
    }

    private string At(Location location) => $"{path}:{location.GetLineSpan().StartLinePosition.Line + 1}";
}
