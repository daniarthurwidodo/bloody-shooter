using System;

namespace BloodyShooter.Tests;

// Links a test to an acceptance criterion in docs/gdd/GDD.md. tools/check_criteria.sh keeps both sides in sync.
[AttributeUsage(AttributeTargets.Method, AllowMultiple = true)]
public sealed class CriterionAttribute(string id) : Attribute
{
    public string Id { get; } = id;
}
