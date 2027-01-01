using engine.codegen;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

using Xunit;

namespace engine.tests.Ecs;

public class ForEachErrorTests
{
    private static readonly MetadataReference[] References =
        ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!)
        .Split(Path.PathSeparator)
        .Select(path => (MetadataReference)MetadataReference.CreateFromFile(path))
        .ToArray();

    [Theory]
    [InlineData("[ForEach] void U(ref A a, in B b, [Resource] B r, Entity e, EntityHandle h, World w) {}", null)]
    [InlineData("[ForEach] [With<A>] void U(ref A a) {}", null)]
    [InlineData("[ForEach] void U(A a) {}", "'a' must be")]
    [InlineData("[ForEach] void U(out A a) { a = default; }", "'a' must be")]
    [InlineData("[ForEach] void U(in A a, in string s) {}", "'s' must be")]
    [InlineData("[ForEach] void U(in A a, [Resource] out B r) { r = default; }", "'r' must be")]
    [InlineData("[ForEach] void U(in A a, [Resource] Entity e) {}", "'e' must be")]
    [InlineData("[ForEach] void U(in A a, ref Entity e) {}", "'e' must be")]
    [InlineData("[ForEach] void U(in A a, in EntityHandle h) {}", "'h' must be")]
    [InlineData("[ForEach] void U(in A a, in World w) {}", "'w' must be")]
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

    private static void AssertError(string source, string? error)
    {
        const string header = "using Engine.Ecs; using Engine.Ecs.Systems; struct A; struct B; ";
        CSharpCompilation compilation = CSharpCompilation.Create("test",
            [CSharpSyntaxTree.ParseText(header + source)], References,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));

        CSharpGeneratorDriver.Create(new ForEachGenerator())
            .RunGeneratorsAndUpdateCompilation(compilation, out Compilation result, out var reported);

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
}
