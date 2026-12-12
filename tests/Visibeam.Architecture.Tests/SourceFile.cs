using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Visibeam.Architecture.Tests;

internal sealed class SourceFile(string path, string text)
{
    private static readonly SyntaxKind[] _deliberateModifiers = [SyntaxKind.SealedKeyword, SyntaxKind.StaticKeyword, SyntaxKind.AbstractKeyword];

    private readonly SyntaxNode _root = CSharpSyntaxTree.ParseText(text, new CSharpParseOptions(LanguageVersion.Preview)).GetRoot();

    public string Path => path;

    public static IEnumerable<SourceFile> All() =>
        RepositoryLayout.FilesWithExtension(".cs").Select(static file => new SourceFile(RepositoryLayout.Relative(file), File.ReadAllText(file)))
            .Concat(RepositoryLayout.FilesWithExtension(".razor").Select(static file => RazorCode.Load(RepositoryLayout.Relative(file), File.ReadAllText(file))));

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
            .Where(access => forbidden.Any(name => access.ToString() == name || access.ToString().EndsWith($".{name}", StringComparison.Ordinal)))
            .Select(access => $"{At(access.GetLocation())} uses {access}");

    public IEnumerable<string> MutableStaticMembers() =>
        _root.DescendantNodes().OfType<MemberDeclarationSyntax>()
            .Where(static member => member.Modifiers.Any(SyntaxKind.StaticKeyword) && IsMutable(member))
            .Select(member => At(member.GetLocation()));

    public IEnumerable<string> BlockingCalls() =>
        _root.DescendantNodes().OfType<MemberAccessExpressionSyntax>()
            .Where(static access => IsBlocking(access))
            .Select(access => $"{At(access.GetLocation())} blocks with {access.Name}");

    public IEnumerable<string> UnsealedClasses() =>
        _root.DescendantNodes().OfType<ClassDeclarationSyntax>()
            .Where(static type => !type.Modifiers.Any(static modifier => _deliberateModifiers.Contains(modifier.Kind())))
            .Select(type => $"{At(type.GetLocation())} {type.Identifier}");

    public IEnumerable<string> TypeUses(IReadOnlyCollection<string> forbidden) =>
        _root.DescendantNodes().OfType<SimpleNameSyntax>()
            .Where(name => forbidden.Contains(name.Identifier.ValueText))
            .Select(name => $"{At(name.GetLocation())} uses {name.Identifier}");

    private static bool IsCommentOrRegion(SyntaxTrivia trivia) => trivia.Kind() is
        SyntaxKind.SingleLineCommentTrivia or SyntaxKind.MultiLineCommentTrivia
        or SyntaxKind.SingleLineDocumentationCommentTrivia or SyntaxKind.MultiLineDocumentationCommentTrivia
        or SyntaxKind.RegionDirectiveTrivia or SyntaxKind.EndRegionDirectiveTrivia or SyntaxKind.DisabledTextTrivia;

    private static bool IsMutable(MemberDeclarationSyntax member) => member switch
    {
        FieldDeclarationSyntax field => !field.Modifiers.Any(SyntaxKind.ReadOnlyKeyword),
        PropertyDeclarationSyntax property => property.AccessorList?.Accessors.Any(
            static accessor => accessor.IsKind(SyntaxKind.SetAccessorDeclaration) && accessor.Body is null && accessor.ExpressionBody is null) == true,
        _ => false,
    };

    private static bool IsBlocking(MemberAccessExpressionSyntax access) => access.Name.Identifier.ValueText switch
    {
        "GetAwaiter" => true,
        "Wait" => access.Parent is InvocationExpressionSyntax,
        "Sleep" => access.Expression.ToString().EndsWith("Thread", StringComparison.Ordinal),
        "Result" => access.Expression is InvocationExpressionSyntax || access.Expression.ToString().EndsWith("Task", StringComparison.OrdinalIgnoreCase),
        _ => false,
    };

    private static int LineCount(SyntaxNode node)
    {
        var span = node.GetLocation().GetLineSpan();
        return span.EndLinePosition.Line - span.StartLinePosition.Line + 1;
    }

    private string At(Location location) => $"{path}:{location.GetLineSpan().StartLinePosition.Line + 1}";
}
