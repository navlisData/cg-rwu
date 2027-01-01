namespace Engine.Ecs.Systems;

/// <summary>
///     Generates the query and the <c>Run</c> method of a system. The marked method is called for every entity that has
///     all components it asks for.
/// </summary>
/// <remarks>
///     Possible parameters, in any order:
///     <list type="bullet">
///         <item><c>ref T</c> or <c>in T</c>: a component the entity must have, to change or only to read</item>
///         <item><see cref="ResourceAttribute">[Resource]</see>: a resource</item>
///         <item><see cref="Entity" />, <see cref="EntityHandle" /> or <see cref="WorldView" /></item>
///     </list>
///     The class has to be <c>partial</c> and derive from <see cref="BaseSystem" />.
/// </remarks>
[AttributeUsage(AttributeTargets.Method)]
public sealed class ForEachAttribute : Attribute;

/// <summary>
///     Fills a parameter of a <see cref="ForEachAttribute">[ForEach]</see> method with a resource instead of a component.
/// </summary>
[AttributeUsage(AttributeTargets.Parameter)]
public sealed class ResourceAttribute : Attribute;

/// <summary>
///     Only visits entities that have the component, for components that are not needed as a parameter.
/// </summary>
[AttributeUsage(AttributeTargets.Method, AllowMultiple = true)]
public sealed class WithAttribute<T> : Attribute where T : struct;

/// <summary>
///     Only visits entities that do not have the component.
/// </summary>
[AttributeUsage(AttributeTargets.Method, AllowMultiple = true)]
public sealed class WithoutAttribute<T> : Attribute where T : struct;

/// <summary>
///     Only visits entities that have at least one of the components.
/// </summary>
[AttributeUsage(AttributeTargets.Method, AllowMultiple = true)]
public sealed class WithAnyAttribute<T1, T2> : Attribute where T1 : struct where T2 : struct;
