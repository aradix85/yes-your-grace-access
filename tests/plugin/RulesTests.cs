// The rules of the code that no analyser knows, held against the plugin's own source.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Xunit;

namespace YesYourGraceAccess.Tests
{
    public class RulesTests
    {
        private const string Edge = "Plugin.cs";

        // Everywhere else a fault goes up to the edge, and from there into the log with its place.
        [Fact]
        public void Only_the_edge_catches()
        {
            None(Nodes(Files("plugin")).OfType<CatchClauseSyntax>().Where(caught => !IsIn(caught, Edge)).Select(Place));
        }

        // What is spoken and what the game calls its things stand in the data files; nameof is no text. What
        // the loader has to be told stands in its attribute, what Windows has to be told in NativeMethods.
        [Fact]
        public void No_words_stand_in_the_code()
        {
            IEnumerable<SyntaxNode> texts = Nodes(Files("plugin")).Where(node => node.IsKind(SyntaxKind.StringLiteralExpression) || node is InterpolatedStringTextSyntax);
            None(texts.Where(text => text.GetFirstToken().ValueText.Any(char.IsLetter) && !IsForTheLoader(text) && !IsIn(text, "NativeMethods.cs")).Select(Place));
        }

        // Called from outside itself. For now a test counts too: the code is there before the keys that will
        // call it. The edge is called by the loader and the engine, and the analysers watch it.
        [Fact]
        public void Nothing_is_there_that_nobody_calls()
        {
            string[] libraries = Directory.GetFiles(AppContext.BaseDirectory, "*.dll").Where(file => !Path.GetFileName(file).StartsWith(nameof(YesYourGraceAccess), StringComparison.Ordinal))
                .Concat(new[] { typeof(object), typeof(Uri), typeof(Enumerable) }.Select(type => type.Assembly.Location)).ToArray();
            List<SyntaxTree> plugin = Files("plugin");
            CSharpCompilation all = CSharpCompilation.Create(null, plugin.Concat(Files("tests", "plugin")), libraries.Select(file => MetadataReference.CreateFromFile(file)));
            Dictionary<SyntaxTree, SemanticModel> meaning = all.SyntaxTrees.ToDictionary(file => file, file => all.GetSemanticModel(file));
            var called = new HashSet<ISymbol>(Nodes(all.SyntaxTrees).Select(node => Called(meaning[node.SyntaxTree], node)).OfType<ISymbol>(), SymbolEqualityComparer.Default);
            IEnumerable<ISymbol> declared = Nodes(plugin).Where(node => !IsIn(node, Edge) && node is MemberDeclarationSyntax or VariableDeclaratorSyntax { Parent.Parent: FieldDeclarationSyntax })
                .Select(node => meaning[node.SyntaxTree].GetDeclaredSymbol(node)).OfType<ISymbol>().Where(symbol => symbol is not INamespaceSymbol && !symbol.IsOverride);
            None(declared.Where(symbol => !called.Contains(symbol)).Select(symbol => symbol.ToDisplayString()));
        }

        private static void None(IEnumerable<string> breaches)
        {
            Assert.True(!breaches.Any(), string.Join(Environment.NewLine, breaches));
        }

        // What a piece of code names, unless it stands inside that very thing.
        private static ISymbol? Called(SemanticModel model, SyntaxNode node)
        {
            ISymbol? named = model.GetSymbolInfo(node).Symbol?.OriginalDefinition;
            for (ISymbol? around = model.GetEnclosingSymbol(node.SpanStart); around != null; around = around.ContainingSymbol)
                if (SymbolEqualityComparer.Default.Equals(around, named)) return null;
            return named;
        }

        private static List<SyntaxTree> Files(params string[] folder)
        {
            return Directory.GetFiles(Path.Combine(folder.Prepend(Root()).ToArray()), "*.cs").Select(file => CSharpSyntaxTree.ParseText(File.ReadAllText(file), path: file)).ToList();
        }

        private static string Root([CallerFilePath] string here = "")
        {
            return Path.Combine(Path.GetDirectoryName(here), "..", "..");
        }

        private static IEnumerable<SyntaxNode> Nodes(IEnumerable<SyntaxTree> files)
        {
            return files.SelectMany(file => file.GetRoot().DescendantNodes());
        }

        private static bool IsIn(SyntaxNode node, string file)
        {
            return Path.GetFileName(node.SyntaxTree.FilePath) == file;
        }

        private static bool IsForTheLoader(SyntaxNode node)
        {
            return IsIn(node, Edge) && node.Ancestors().OfType<AttributeSyntax>().Any();
        }

        private static string Place(SyntaxNode node)
        {
            return Path.GetFileName(node.SyntaxTree.FilePath) + " " + node.GetLocation().GetLineSpan().StartLinePosition + " " + node;
        }
    }
}
