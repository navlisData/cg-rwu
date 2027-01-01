using System.Collections.Immutable;

using Engine.Codegen;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

using Xunit;

namespace Engine.Tests.Ecs;

public sealed class ForEachErrorTests
{
    private static readonly MetadataReference[] References =
        ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!)
        .Split(Path.PathSeparator)
        .Select(path => (MetadataReference)MetadataReference.CreateFromFile(path))
        .ToArray();

    [Theory]
    [InlineData("[ForEach] void U(ref A a, in B b, [Resource] B r, Entity e, EntityHandle h, WorldView w) {}", null)]
    [InlineData("[ForEach] [With<A>] void U(ref A a) {}", null)]
    [InlineData("[ForEach] void U(A a) {}", "'a' must be")]
    [InlineData("[ForEach] void U(out A a) { a = default; }", "'a' must be")]
    [InlineData("[ForEach] void U(in A a, in string s) {}", "'s' must be")]
    [InlineData("[ForEach] void U(in A a, [Resource] out B r) { r = default; }", "'r' must be")]
    [InlineData("[ForEach] void U(in A a, [Resource] Entity e) {}", "'e' must be")]
    [InlineData("[ForEach] void U(in A a, ref Entity e) {}", "'e' must be")]
    [InlineData("[ForEach] void U(in A a, in EntityHandle h) {}", "'h' must be")]
    [InlineData("[ForEach] void U(in A a, in WorldView w) {}", "'w' must be")]
    [InlineData("[ForEach] void U(in A a, World w) {}", "'w' must be")]
    [InlineData("[ForEach] void U(Entity e) {}", "at least one component")]
    [InlineData("[ForEach] [WithAny<A, B>] void U(Entity e) {}", "at least one component")]
    [InlineData("[ForEach] [Without<A>] void U(ref A a) {}", "never runs")]
    [InlineData("[ForEach] [With<B>] [Without<B>] void U(ref A a) {}", "never runs")]
    [InlineData("[ForEach] void U<T>(in A a) {}", "generic")]
    [InlineData("[ForEach] void U(in A a) {} [ForEach] void V(in A a) {}", "more than one")]
    public void ReportsWrongMethods(string method, string? error)
    {
        AssertError($"partial class S : BaseSystem {{ {method} }}", error);
    }

    [Theory]
    [InlineData("class S : BaseSystem { [ForEach] void U(in A a) {} }")]
    [InlineData("partial class S { [ForEach] void U(in A a) {} }")]
    [InlineData("partial class Outer { partial class S : BaseSystem { [ForEach] void U(in A a) {} } }")]
    public void ReportsWrongClasses(string source)
    {
        AssertError(source, "partial, non-nested class");
    }

    [Theory]
    [InlineData("e.Add(new B());", "CS1061")]
    [InlineData("e.Remove<A>();", "CS1061")]
    [InlineData("e.Destroy();", "CS1061")]
    [InlineData("w.Create();", "CS1061")]
    [InlineData("w.Add(e.ToEntity(), new B());", "CS1061")]
    [InlineData("w.DestroyEntity(e.ToEntity());", "CS1061")]
    [InlineData("w.Commands.Apply();", "CS1061")]
    [InlineData("World world = w;", "CS0029")]
    [InlineData("World world = w.World;", "CS1061")]
    [InlineData("e.Commands.Add(new B()).Remove<A>().Destroy();", null)]
    [InlineData("w.Commands.Create().Add(new B());", null)]
    public void SystemsCanOnlyQueueEntityChanges(string body, string? error)
    {
        (Compilation result, _) =
            Generate($"partial class S : BaseSystem {{ [ForEach] void U(in A a, EntityHandle e, WorldView w) {{ {body} }} }}");

        Assert.Equal(error is null ? [] : [error],
            result.GetDiagnostics().Where(d => d.Severity == DiagnosticSeverity.Error).Select(d => d.Id));
    }

    private static void AssertError(string source, string? error)
    {
        (Compilation result, ImmutableArray<Diagnostic> reported) = Generate(source);

        if (error is null)
        {
            Assert.Empty(result.GetDiagnostics().Where(d => d.Severity == DiagnosticSeverity.Error));
        }
        else
        {
            Assert.NotEmpty(reported);
            Assert.All(reported, d => Assert.Contains(error, d.GetMessage()));
        }
    }

    private static (Compilation Result, ImmutableArray<Diagnostic> Reported) Generate(string source)
    {
        const string header = "using Engine.Ecs; using Engine.Ecs.Systems; struct A; struct B; ";
        CSharpCompilation compilation = CSharpCompilation.Create("test",
            [CSharpSyntaxTree.ParseText(header + source)], References,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));

        CSharpGeneratorDriver.Create(new ForEachGenerator())
            .RunGeneratorsAndUpdateCompilation(compilation, out Compilation result,
                out ImmutableArray<Diagnostic> reported);
        return (result, reported);
    }
}