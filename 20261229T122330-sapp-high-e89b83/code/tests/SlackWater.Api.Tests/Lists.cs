using NUnit.Framework.Constraints;

namespace SlackWater.Api.Tests;

internal static class Lists
{
    public static IResolveConstraint InOrder(params string[] texts) => Is.EqualTo(texts);

    public static IResolveConstraint InAnyOrder(params string[] texts) => Is.EquivalentTo(texts);
}
