extern alias Analyzers;

namespace CSharpV.Analyzers.Test;

using System;
using System.Globalization;
using Microsoft.CodeAnalysis;
using NUnit.Framework;
using LocalizedFormat = Analyzers::CSharpV.Analyzers.LocalizedFormat;
using LocalizedText = Analyzers::CSharpV.Analyzers.LocalizedText;

[TestFixture]
internal sealed class LocalizedFormatTests
{
    private const string GetterName = "AccessorMissingGetter";
    private const string SetterName = "AccessorMissingSetter";
    private const string Kind = "property";
    private const string Name = "Count";
    private const string UnknownName = "UnknownResource";

    [Test]
    public void TestSameNameAndArgumentsAreEqual()
    {
        LocalizedFormat First = new(GetterName, Kind, Name);
        LocalizedFormat Second = new(GetterName, Kind, Name);

        using IDisposable Scope = Assert.EnterMultipleScope();
        Assert.That(First, Is.EqualTo(Second));
        Assert.That(First.GetHashCode(), Is.EqualTo(Second.GetHashCode()));
    }

    [Test]
    public void TestDifferentNamesAreNotEqual()
    {
        LocalizedFormat First = new(GetterName, Kind, Name);
        LocalizedFormat Second = new(SetterName, Kind, Name);

        Assert.That(First, Is.Not.EqualTo(Second));
    }

    [Test]
    public void TestDifferentArgumentsAreNotEqual()
    {
        LocalizedFormat First = new(GetterName, Kind, Name);
        LocalizedFormat Second = new(GetterName, Kind, "Length");

        Assert.That(First, Is.Not.EqualTo(Second));
    }

    [Test]
    public void TestOtherLocalizableStringIsNotEqual()
    {
        LocalizedFormat First = new(GetterName, Kind, Name);
        LocalizableString Second = LocalizedText.Create(GetterName, Kind, Name);

        Assert.That(First, Is.Not.EqualTo(Second));
    }

    // A name that no resource has gives an empty text, rather than an exception.
    [Test]
    public void TestUnknownNameGivesEmptyText()
    {
        LocalizedFormat Text = new(UnknownName, Kind, Name);

        Assert.That(Text.ToString(CultureInfo.InvariantCulture), Is.Empty);
    }
}
