using System.IO;
using System.Xml.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Xunit;

namespace SoftCal.App.Tests;

/// <summary>
/// The English texts written in the source code, as language files name them: <c>$"Connected to {phone}."</c> is
/// "Connected to {0}.". A text with a choice inside (<c>{(on ? "on" : "off")}</c>) is every text it can become.
/// </summary>
internal static class SourceTexts
{
    private const char Place = '\uFFFC';
    private const int MostVariants = 400;

    public static string Root { get; } = FindRoot();

    /// <summary>The texts a C# file puts on the screen: those it hands to <c>Tr</c> and <c>TrFormat</c>.</summary>
    public static IReadOnlySet<string> OfCode(string path)
    {
        var root = CSharpSyntaxTree.ParseText(File.ReadAllText(Path.Combine(Root, path)), cancellationToken: TestContext.Current.CancellationToken).GetRoot(TestContext.Current.CancellationToken);
        var constants = root.DescendantNodes().OfType<VariableDeclaratorSyntax>()
            .Where(v => v.Initializer is not null && v.Ancestors().OfType<MemberDeclarationSyntax>().First() is var member
                && (v.Parent?.Parent is LocalDeclarationStatementSyntax { IsConst: true } || member is FieldDeclarationSyntax f && (f.Modifiers.Any(SyntaxKind.ConstKeyword) || (f.Modifiers.Any(SyntaxKind.StaticKeyword) && IsText(v.Initializer.Value)))))
            .GroupBy(v => v.Identifier.Text)
            .Where(g => g.Count() == 1)
            .ToDictionary(g => g.Key, g => g.Single().Initializer!.Value);
        var texts = new HashSet<string>(StringComparer.Ordinal);
        foreach (var call in root.DescendantNodes().OfType<InvocationExpressionSyntax>())
        {
            if (call.Expression is IdentifierNameSyntax { Identifier.Text: "Tr" or "TrFormat" } && Text(call.ArgumentList.Arguments[0].Expression) is { } text && IsText(text))
            {
                texts.UnionWith(Variants(text, constants).Select(Numbered));
            }
        }

        return texts;
    }

    /// <summary>The texts of a XAML file: what an element shows, its tooltip and its name for screen readers.</summary>
    public static IReadOnlySet<string> OfXaml(string path) => XDocument.Load(Path.Combine(Root, path)).Descendants()
        .SelectMany(e => e.Attributes())
        .Where(a => a.Name.LocalName is "Text" or "Content" or "Header" or "ToolTip" or "Title" or "AutomationProperties.Name" or "AutomationProperties.HelpText")
        .Select(a => a.Value)
        .Where(v => !v.StartsWith('{') && v.Any(char.IsLetter) && v.Any(char.IsAscii))
        .ToHashSet(StringComparer.Ordinal);

    private static bool IsText(ExpressionSyntax e) => e switch
    {
        LiteralExpressionSyntax l => l.IsKind(SyntaxKind.StringLiteralExpression),
        InterpolatedStringExpressionSyntax => true,
        BinaryExpressionSyntax b => (b.IsKind(SyntaxKind.AddExpression) || b.IsKind(SyntaxKind.CoalesceExpression)) && (IsText(b.Left) || IsText(b.Right)),
        ParenthesizedExpressionSyntax p => IsText(p.Expression),
        ConditionalExpressionSyntax c => IsText(Text(c.WhenTrue)) || IsText(Text(c.WhenFalse)),
        _ => false,
    };

    /// <summary>What <c>string.Create(culture, $"…")</c> makes is the text in it.</summary>
    private static ExpressionSyntax Text(ExpressionSyntax e) =>
        e is InvocationExpressionSyntax { Expression: MemberAccessExpressionSyntax { Name.Identifier.Text: "Create" }, ArgumentList.Arguments: [_, { Expression: var made }] } ? made : e;

    private static List<string> Variants(ExpressionSyntax expression, Dictionary<string, ExpressionSyntax> constants)
    {
        List<string> Of(ExpressionSyntax e) => Variants(e, constants);
        switch (Text(expression))
        {
            case LiteralExpressionSyntax l when l.IsKind(SyntaxKind.StringLiteralExpression):
                return [l.Token.ValueText];
            case InterpolatedStringExpressionSyntax s:
                var all = new List<string> { string.Empty };
                foreach (var content in s.Contents)
                {
                    all = Join(all, content switch
                    {
                        InterpolatedStringTextSyntax t => [t.TextToken.ValueText],
                        InterpolationSyntax { Expression: var e } => Of(e),
                        _ => [Place.ToString()],
                    });
                }

                return all;
            case BinaryExpressionSyntax b when b.IsKind(SyntaxKind.AddExpression):
                return Join(Of(b.Left), Of(b.Right));
            case BinaryExpressionSyntax b when b.IsKind(SyntaxKind.CoalesceExpression):
                return [.. Of(b.Left), .. Of(b.Right)];
            case ParenthesizedExpressionSyntax p:
                return Of(p.Expression);
            case ConditionalExpressionSyntax c:
                return [.. Of(c.WhenTrue), .. Of(c.WhenFalse)];
            case MemberAccessExpressionSyntax { Name.Identifier.Text: "Empty" }:
                return [string.Empty];
            case MemberAccessExpressionSyntax { Name.Identifier.Text: "NewLine" }:
                return ["\n"];
            case IdentifierNameSyntax i when constants.TryGetValue(i.Identifier.Text, out var value):
                return Of(value);
            default:
                return [Place.ToString()];
        }
    }

    private static List<string> Join(List<string> left, List<string> right) =>
        left.Count * right.Count > MostVariants ? [.. left.Select(l => l + Place)] : [.. left.SelectMany(l => right.Select(r => l + r))];

    /// <summary>Places numbered from left to right.</summary>
    private static string Numbered(string text)
    {
        var parts = text.Split(Place);
        return string.Concat(parts.Select((part, i) => i == 0 ? part : $"{{{i - 1}}}{part}"));
    }

    private static string FindRoot()
    {
        var folder = new DirectoryInfo(AppContext.BaseDirectory);
        while (folder is not null && !File.Exists(Path.Combine(folder.FullName, "SoftColorCalibrator.slnx")))
        {
            folder = folder.Parent;
        }

        return folder?.FullName ?? throw new InvalidOperationException("The repository was not found above the tests.");
    }
}
