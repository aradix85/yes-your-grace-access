// The plugin's own source and that of its tests, read as the compiler reads it.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace YesYourGraceAccess.Tests
{
    internal static class Source
    {
        private static readonly char slash = Path.DirectorySeparatorChar;
        private static readonly SyntaxTree[] plugin = Files("plugin"), tests = Files("tests" + slash + "plugin");
        private static readonly CSharpCompilation all = CSharpCompilation.Create(null, plugin.Concat(tests), Libraries(),
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, nullableContextOptions: NullableContextOptions.Enable));
        private static readonly Dictionary<SyntaxTree, SemanticModel> models = all.SyntaxTrees.ToDictionary(file => file, file => all.GetSemanticModel(file));

        public static IEnumerable<SyntaxNode> Plugin => Nodes(plugin);

        public static IEnumerable<SyntaxNode> PluginAndTests => Nodes(plugin.Concat(tests));

        // What the compiler takes a piece of code for.
        public static SemanticModel Meaning(SyntaxNode node)
        {
            return models[node.SyntaxTree];
        }

        public static string File(SyntaxNode node)
        {
            return Path.GetFileName(node.SyntaxTree.FilePath);
        }

        public static string Place(SyntaxNode node)
        {
            return File(node) + " " + node.GetLocation().GetLineSpan().StartLinePosition + " " + node;
        }

        private static IEnumerable<SyntaxNode> Nodes(IEnumerable<SyntaxTree> files)
        {
            return files.SelectMany(file => file.GetRoot().DescendantNodes(descendIntoTrivia: true));
        }

        private static SyntaxTree[] Files(string folder)
        {
            return Directory.GetFiles(Path.Combine(Root(), folder), "*.cs", SearchOption.AllDirectories).Where(file => !file.Contains(slash + "obj" + slash))
                .Select(file => CSharpSyntaxTree.ParseText(System.IO.File.ReadAllText(file), path: file)).ToArray();
        }

        private static string Root([CallerFilePath] string here = "")
        {
            return Path.GetFullPath(Path.Combine(Path.GetDirectoryName(here), "..", ".."));
        }

        private static IEnumerable<MetadataReference> Libraries()
        {
            return Directory.GetFiles(AppContext.BaseDirectory, "*.dll").Where(file => !Path.GetFileName(file).StartsWith(nameof(YesYourGraceAccess), StringComparison.Ordinal))
                .Concat(new[] { typeof(object), typeof(Uri), typeof(Enumerable) }.Select(type => type.Assembly.Location)).Select(file => MetadataReference.CreateFromFile(file));
        }
    }
}
