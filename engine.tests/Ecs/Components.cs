namespace engine.tests.Ecs;

internal record struct A(int Value);

internal record struct B(int Value);

internal record struct C(int Value);

internal record struct NeverAdded;

/// Nesting this gives as many different component types as needed.
internal record struct Nested<T>;
