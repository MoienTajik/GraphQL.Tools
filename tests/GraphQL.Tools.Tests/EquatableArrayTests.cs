using System.Collections;
using System.Collections.Immutable;
using AutoFixture;
using GraphQL.Tools.Model;

namespace GraphQL.Tools.Tests;

[TestFixture]
internal sealed class EquatableArrayTests
{
    private Fixture _fixture = null!;

    [SetUp]
    public void SetUp() => _fixture = new Fixture();

    [Test]
    public void Equals_SameItemsInSameOrder_IsTrue()
    {
        var items = _fixture.CreateMany<string>(3).ToArray();
        EquatableArray<string> first = [.. items];
        EquatableArray<string> second = [.. items];

        first.Equals(second).Should().BeTrue();
        (first == second).Should().BeTrue();
        (first != second).Should().BeFalse();
        first.Equals((object)second).Should().BeTrue();
        first.GetHashCode().Should().Be(second.GetHashCode());
    }

    [Test]
    public void Equals_SameItemsInDifferentOrder_IsFalse()
    {
        var items = _fixture.CreateMany<string>(3).ToArray();
        EquatableArray<string> first = [.. items];
        EquatableArray<string> second = [.. items.Reverse()];

        first.Equals(second).Should().BeFalse();
        (first != second).Should().BeTrue();
    }

    [Test]
    public void Equals_DifferentLength_IsFalse()
    {
        var items = _fixture.CreateMany<int>(3).ToArray();
        EquatableArray<int> first = [.. items];
        EquatableArray<int> second = [.. items.Take(2)];

        (first == second).Should().BeFalse();
    }

    [Test]
    public void Equals_OtherType_IsFalse()
    {
        EquatableArray<int> array = [1];

        array.Equals("1").Should().BeFalse();
        array.Equals(null).Should().BeFalse();
    }

    [Test]
    public void Default_BehavesLikeEmpty()
    {
        EquatableArray<string> defaultArray = default;
        EquatableArray<string> emptyArray = [];
        var fromDefaultImmutable = new EquatableArray<string>(default(ImmutableArray<string>));

        defaultArray.Count.Should().Be(0);
        defaultArray.Should().BeEmpty();
        (defaultArray == emptyArray).Should().BeTrue();
        (fromDefaultImmutable == emptyArray).Should().BeTrue();
        defaultArray.GetHashCode().Should().Be(emptyArray.GetHashCode());
    }

    [Test]
    public void Indexer_Count_AndEnumeration_ExposeItemsInOrder()
    {
        var items = _fixture.CreateMany<string>(4).ToArray();
        EquatableArray<string> array = [.. items];
        var enumerated = new List<string>();

        foreach (var item in array)
        {
            enumerated.Add(item);
        }

        array.Count.Should().Be(4);
        array[2].Should().Be(items[2]);
        enumerated.Should().Equal(items);
        ((IEnumerable<string>)array).Should().Equal(items);
        ((IEnumerable)array).Cast<string>().Should().Equal(items);
    }

    [Test]
    public void ToEquatableArray_CopiesTheSequence()
    {
        var items = _fixture.CreateMany<int>(5).ToList();

        var array = items.ToEquatableArray();
        items.Clear();

        array.Count.Should().Be(5);
    }
}
