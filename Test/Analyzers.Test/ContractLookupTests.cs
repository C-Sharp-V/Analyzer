extern alias Analyzers;

namespace CSharpV.Analyzers.Test;

using System.Linq;
using CSharpV.Models;
using NUnit.Framework;
using ContractLookup = Analyzers::CSharpV.Analyzers.ContractLookup;

[TestFixture]
internal sealed class ContractLookupTests
{
    private const string LocalCondition = "value > 0";
    private const string InheritedCondition = "value >= 0";

    [TestCase(ThrowBehavior.Unspecified, ThrowBehavior.Unspecified, ThrowBehavior.Unspecified)]
    [TestCase(ThrowBehavior.Unspecified, ThrowBehavior.NoThrow, ThrowBehavior.NoThrow)]
    [TestCase(ThrowBehavior.Unspecified, ThrowBehavior.MayThrow, ThrowBehavior.MayThrow)]
    [TestCase(ThrowBehavior.NoThrow, ThrowBehavior.Unspecified, ThrowBehavior.NoThrow)]
    [TestCase(ThrowBehavior.NoThrow, ThrowBehavior.MayThrow, ThrowBehavior.NoThrow)]
    [TestCase(ThrowBehavior.MayThrow, ThrowBehavior.Unspecified, ThrowBehavior.MayThrow)]
    [TestCase(ThrowBehavior.MayThrow, ThrowBehavior.NoThrow, ThrowBehavior.MayThrow)]
    public void TestThrowBehavior(ThrowBehavior local, ThrowBehavior inherited, ThrowBehavior expected)
    {
        MemberContract Effective = ContractLookup.Complete(MemberContract.Empty with { ThrowBehavior = local }, MemberContract.Empty with { ThrowBehavior = inherited });

        Assert.That(Effective.ThrowBehavior, Is.EqualTo(expected));
    }

    [Test]
    public void TestLocalPreconditionsReplaceInheritedPreconditions()
    {
        MemberContract Effective = ContractLookup.Complete(CreateContract(LocalCondition), CreateContract(InheritedCondition));

        Assert.That(Effective.Preconditions.Select(p => p.Condition), Is.EqualTo([LocalCondition]));
    }

    [Test]
    public void TestInheritedPreconditionsApplyWithoutLocalPreconditions()
    {
        MemberContract Effective = ContractLookup.Complete(MemberContract.Empty, CreateContract(InheritedCondition));

        Assert.That(Effective.Preconditions.Select(p => p.Condition), Is.EqualTo([InheritedCondition]));
    }

    [Test]
    public void TestLocalPreconditionsApplyWithoutInheritedPreconditions()
    {
        MemberContract Effective = ContractLookup.Complete(CreateContract(LocalCondition), MemberContract.Empty);

        Assert.That(Effective.Preconditions.Select(p => p.Condition), Is.EqualTo([LocalCondition]));
    }

    private static MemberContract CreateContract(string condition)
        => MemberContract.Empty with { Preconditions = [Precondition.Empty with { Condition = condition }] };
}
