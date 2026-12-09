using Bridle.Application.Common.Models;

namespace Bridle.UnitTests.Common;

public sealed class PageRequestTests
{
    [Fact]
    public void Defaults_apply_when_nothing_is_given()
    {
        var page = PageRequest.Create(null, null, null);

        page.Page.ShouldBe(1);
        page.PageSize.ShouldBe(PageRequest.DefaultPageSize);
        page.Search.ShouldBeNull();
        page.Skip.ShouldBe(0);
    }

    [Theory]
    [InlineData(0, 1)]
    [InlineData(-5, 1)]
    [InlineData(3, 3)]
    public void Page_is_at_least_one(int requested, int expected) =>
        PageRequest.Create(requested, null, null).Page.ShouldBe(expected);

    [Theory]
    [InlineData(0, 1)]
    [InlineData(10_000, PageRequest.MaxPageSize)]
    [InlineData(50, 50)]
    public void Page_size_is_clamped(int requested, int expected) =>
        PageRequest.Create(1, requested, null).PageSize.ShouldBe(expected);

    [Fact]
    public void Search_is_trimmed_and_capped()
    {
        PageRequest.Create(1, 10, "   ").Search.ShouldBeNull();
        PageRequest.Create(1, 10, "  term  ").Search.ShouldBe("term");
        PageRequest.Create(1, 10, new string('x', 500)).Search!.Length.ShouldBe(PageRequest.MaxSearchLength);
    }

    [Fact]
    public void Skip_follows_page_and_size() => PageRequest.Create(3, 20, null).Skip.ShouldBe(40);

    [Theory]
    [InlineData(null, "createdat", true)]
    [InlineData("title", "title", false)]
    [InlineData("-Title", "title", true)]
    public void Sort_is_parsed_into_key_and_direction(string? sort, string key, bool descending)
    {
        var parsed = PageRequest.ParseSort(sort, "createdat", defaultDescending: true);

        parsed.Key.ShouldBe(key);
        parsed.Descending.ShouldBe(descending);
    }
}
