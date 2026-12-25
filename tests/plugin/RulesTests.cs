// The rules of the code that no analyser knows, held against the plugin's own source.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Xunit;

namespace YesYourGraceAccess.Tests
{
    public class RulesTests
    {
        private const string Edge = "Plugin.cs";

        // Everywhere else a fault goes up to the edge, and from there into the log with its place. Private, so
        // that no other file can wrap itself in it.
        [Fact]
        public void Only_the_edge_catches_and_in_one_place()
        {
            List<CatchClauseSyntax> caught = Source.Plugin.OfType<CatchClauseSyntax>().ToList();
            None(caught.Where(one => Source.File(one) != Edge || !one.FirstAncestorOrSelf<MethodDeclarationSyntax>()!.Modifiers.Any(SyntaxKind.PrivateKeyword)).Concat(caught.Skip(1)).Select(Source.Place));
        }

        // What is spoken and what the game calls its things stand in the data files; nameof is no text. What
        // the loader has to be told stands in its attribute, what Windows has to be told in NativeMethods. The
        // name of a data file is one that lies beside the code.
        [Fact]
        public void No_words_stand_in_the_code()
        {
            IEnumerable<SyntaxNode> texts = Source.Plugin.Where(node => node.IsKind(SyntaxKind.StringLiteralExpression) || node is InterpolatedStringTextSyntax);
            None(texts.Where(text => text.GetFirstToken().ValueText.Any(char.IsLetter) && !IsForTheLoader(text) && !IsDataFile(text) && Source.File(text) != "NativeMethods.cs").Select(Source.Place));
        }

        // What we declare ourselves as never null is not looked at for null. A thing of the engine is: it is null
        // once it is gone, by an operator of its own.
        [Fact]
        public void Nothing_guards_against_what_cannot_be()
        {
            None(Source.Plugin.Where(node => LookedAt(node) is ExpressionSyntax thing && IsNeverNull(Source.Meaning(node).GetSymbolInfo(thing).Symbol)
                && Source.Meaning(node).GetSymbolInfo(node).Symbol is not IMethodSymbol { MethodKind: MethodKind.UserDefinedOperator }).Select(Source.Place));
        }

        // An exception to a rule stands in .editorconfig, with its reason.
        [Fact]
        public void Nothing_silences_a_rule_on_the_spot()
        {
            None(Source.Plugin.Where(node => node is PragmaWarningDirectiveTriviaSyntax or AttributeSyntax { Name: IdentifierNameSyntax { Identifier.Text: "SuppressMessage" } }).Select(Source.Place));
        }

        // Called from outside itself, and not only by a test. What the engine calls is private and in the edge, and the
        // analysers watch it. Two that only call each other slip through.
        [Fact]
        public void Nothing_is_there_that_nobody_calls()
        {
            var called = new HashSet<ISymbol>(Source.Plugin.SelectMany(Called), SymbolEqualityComparer.Default);
            IEnumerable<ISymbol> declared = Source.Plugin.Where(node => node is MemberDeclarationSyntax or VariableDeclaratorSyntax { Parent.Parent: FieldDeclarationSyntax })
                .Select(node => Source.Meaning(node).GetDeclaredSymbol(node)).OfType<ISymbol>();
            None(declared.Where(symbol => !called.Contains(symbol) && !IsCalledFromOutside(symbol)).Select(symbol => symbol.ToDisplayString()));
        }

        // The tests on what a script shows go by the steps tools\windows.py takes out of the game's files, and the plugin by those it
        // knows itself. The camera is not among them: the engine tells of that apart.
        [Fact]
        public void The_plugin_knows_the_steps_that_show_something()
        {
            IEnumerable<string> known = Source.Plugin.Where(node => Source.File(node) == "Films.cs").OfType<SwitchExpressionArmSyntax>()
                .Select(arm => arm.Pattern switch { DeclarationPatternSyntax pattern => pattern.Type, RecursivePatternSyntax pattern => pattern.Type, _ => null }).OfType<TypeSyntax>().Select(type => type.ToString());
            Assert.Equal(GameWindow.KindsOfSteps.Where(kind => kind != "ActionCamera").OrderBy(kind => kind, StringComparer.Ordinal), known.OrderBy(kind => kind, StringComparer.Ordinal));
        }

        private static void None(IEnumerable<string> breaches)
        {
            Assert.True(!breaches.Any(), string.Join(Environment.NewLine, breaches));
        }

        private static bool IsForTheLoader(SyntaxNode node)
        {
            return Source.File(node) == Edge && node.Ancestors().OfType<AttributeSyntax>().Any();
        }

        private static bool IsDataFile(SyntaxNode node)
        {
            return node is LiteralExpressionSyntax && File.Exists(Path.Combine(Path.GetDirectoryName(node.SyntaxTree.FilePath), node.GetFirstToken().ValueText));
        }

        private static ExpressionSyntax? LookedAt(SyntaxNode node)
        {
            return node switch
            {
                BinaryExpressionSyntax { RawKind: (int)SyntaxKind.CoalesceExpression } or => or.Left,
                BinaryExpressionSyntax { Right.RawKind: (int)SyntaxKind.NullLiteralExpression } compared => compared.Left,
                AssignmentExpressionSyntax { RawKind: (int)SyntaxKind.CoalesceAssignmentExpression } filled => filled.Left,
                ConditionalAccessExpressionSyntax access => access.Expression,
                IsPatternExpressionSyntax { Pattern: ConstantPatternSyntax { Expression.RawKind: (int)SyntaxKind.NullLiteralExpression } or UnaryPatternSyntax { Pattern: ConstantPatternSyntax { Expression.RawKind: (int)SyntaxKind.NullLiteralExpression } } } asked => asked.Expression,
                _ => null,
            };
        }

        private static bool IsNeverNull(ISymbol? symbol)
        {
            NullableAnnotation declared = symbol switch
            {
                IParameterSymbol parameter => parameter.NullableAnnotation,
                IFieldSymbol field => field.NullableAnnotation,
                IPropertySymbol property => property.NullableAnnotation,
                IMethodSymbol method => method.ReturnNullableAnnotation,
                _ => NullableAnnotation.None,
            };
            return declared == NullableAnnotation.NotAnnotated && symbol!.Locations.Any(place => place.IsInSource);
        }

        // What a piece of code names and the class that is in, unless it stands inside that very thing.
        private static IEnumerable<ISymbol> Called(SyntaxNode node)
        {
            SymbolInfo info = Source.Meaning(node).GetSymbolInfo(node);
            IEnumerable<ISymbol> named = (info.Symbol == null ? info.CandidateSymbols : new[] { info.Symbol }.AsEnumerable()).Select(symbol => ((symbol as IMethodSymbol)?.ReducedFrom ?? symbol).OriginalDefinition);
            var around = new List<ISymbol>();
            for (ISymbol? one = Source.Meaning(node).GetEnclosingSymbol(node.SpanStart); one != null; one = one.ContainingSymbol) around.Add(one);
            return named.SelectMany(symbol => new[] { symbol, symbol.ContainingType }).OfType<ISymbol>().Where(symbol => !around.Contains(symbol, SymbolEqualityComparer.Default));
        }

        private static bool IsCalledFromOutside(ISymbol symbol)
        {
            return symbol is INamespaceSymbol || symbol.IsOverride || symbol.Name == nameof(Plugin)
                || (symbol.ContainingType?.Name == nameof(Plugin) && symbol.DeclaredAccessibility == Accessibility.Private)
                || (symbol.ContainingType is INamedTypeSymbol type && type.AllInterfaces.SelectMany(contract => contract.GetMembers()).Any(member => SymbolEqualityComparer.Default.Equals(type.FindImplementationForInterfaceMember(member), symbol)));
        }
    }
}
