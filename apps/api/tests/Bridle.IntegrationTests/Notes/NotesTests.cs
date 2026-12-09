using System.Net;
using Bridle.Application.Common.Authorization;
using Bridle.Domain.Auditing;
using Bridle.Infrastructure.Persistence;
using Bridle.IntegrationTests.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace Bridle.IntegrationTests.Notes;

/// <summary>The reference module's contract, end to end. A new feature's tests can follow the same outline.</summary>
public sealed class NotesTests(ApiFactory factory) : IntegrationTest(factory)
{
    private static async Task<Guid> CreateAsync(HttpClient client, string title, string? content = null, bool isPinned = false)
    {
        var created = await client.PostEnvelopeAsync("/api/notes", new { title, content, isPinned });
        created.Status.ShouldBe(HttpStatusCode.Created);
        return created.Data.GetProperty("id").GetGuid();
    }

    [Fact]
    public async Task A_created_note_can_be_read_back()
    {
        var client = await AsAdminAsync();

        var created = await client.PostEnvelopeAsync("/api/notes", new { title = "  First note  ", content = "Body", isPinned = true });

        created.Status.ShouldBe(HttpStatusCode.Created);
        created.Data.GetProperty("title").GetString().ShouldBe("First note");
        var id = created.Data.GetProperty("id").GetGuid();

        var read = await client.GetEnvelopeAsync($"/api/notes/{id}");
        read.Status.ShouldBe(HttpStatusCode.OK);
        read.Data.GetProperty("content").GetString().ShouldBe("Body");
        read.Data.GetProperty("isPinned").GetBoolean().ShouldBeTrue();
    }

    [Fact]
    public async Task Creating_a_note_validates_the_input()
    {
        var client = await AsAdminAsync();

        var response = await client.PostEnvelopeAsync("/api/notes", new { title = "", content = new string('x', 10_001), isPinned = false });

        response.Status.ShouldBe(HttpStatusCode.BadRequest);
        response.ErrorCode.ShouldBe("validation.failed");
        response.FieldCodes("title").ShouldContain("validation.required");
        response.FieldCodes("content").ShouldContain("validation.max_length");
    }

    [Fact]
    public async Task A_missing_note_is_not_found()
    {
        var client = await AsAdminAsync();

        var response = await client.GetEnvelopeAsync($"/api/notes/{Guid.NewGuid()}");

        response.Status.ShouldBe(HttpStatusCode.NotFound);
        response.ErrorCode.ShouldBe("notes.not_found");
    }

    [Fact]
    public async Task Updating_a_note_replaces_its_fields_and_refreshes_the_cache()
    {
        var client = await AsAdminAsync();
        var id = await CreateAsync(client, "Draft");
        (await client.GetEnvelopeAsync($"/api/notes/{id}")).Status.ShouldBe(HttpStatusCode.OK);

        var updated = await client.PutEnvelopeAsync($"/api/notes/{id}", new { title = "Final", content = "Done", isPinned = true });

        updated.Status.ShouldBe(HttpStatusCode.OK);
        updated.Data.GetProperty("updatedAt").ValueKind.ShouldNotBe(System.Text.Json.JsonValueKind.Null);
        var read = await client.GetEnvelopeAsync($"/api/notes/{id}");
        read.Data.GetProperty("title").GetString().ShouldBe("Final");
    }

    [Fact]
    public async Task Updating_a_missing_note_is_not_found()
    {
        var client = await AsAdminAsync();

        var response = await client.PutEnvelopeAsync($"/api/notes/{Guid.NewGuid()}", new { title = "x", content = (string?)null, isPinned = false });

        response.Status.ShouldBe(HttpStatusCode.NotFound);
        response.ErrorCode.ShouldBe("notes.not_found");
    }

    [Fact]
    public async Task Deleting_a_note_hides_it_but_keeps_the_row_and_the_audit_trail()
    {
        var client = await AsAdminAsync();
        var id = await CreateAsync(client, "Temporary");
        (await client.GetEnvelopeAsync($"/api/notes/{id}")).Status.ShouldBe(HttpStatusCode.OK);

        var deleted = await client.DeleteEnvelopeAsync($"/api/notes/{id}");

        deleted.Status.ShouldBe(HttpStatusCode.NoContent);
        (await client.GetEnvelopeAsync($"/api/notes/{id}")).Status.ShouldBe(HttpStatusCode.NotFound);
        (await client.DeleteEnvelopeAsync($"/api/notes/{id}")).Status.ShouldBe(HttpStatusCode.NotFound);

        var row = await Factory.QueryAsync(db => db.Notes.IgnoreQueryFilters([QueryFilters.SoftDelete])
            .SingleAsync(note => note.Id == id, TestContext.Current.CancellationToken));
        row.IsDeleted.ShouldBeTrue();
        row.DeletedBy.ShouldNotBeNull();

        var actions = await Factory.QueryAsync(db => db.AuditEntries
            .Where(entry => entry.EntityId == id)
            .Select(entry => entry.Action)
            .ToListAsync(TestContext.Current.CancellationToken));
        actions.ShouldBe([AuditAction.Created, AuditAction.Deleted], ignoreOrder: true);
    }

    [Fact]
    public async Task Changes_are_audited_with_old_and_new_values()
    {
        var client = await AsAdminAsync();
        var id = await CreateAsync(client, "Before");

        await client.PutEnvelopeAsync($"/api/notes/{id}", new { title = "After", content = (string?)null, isPinned = false });

        var changes = await Factory.QueryAsync(db => db.AuditEntries
            .Where(entry => entry.EntityId == id && entry.Action == AuditAction.Updated)
            .Select(entry => entry.Changes)
            .SingleAsync(TestContext.Current.CancellationToken));
        changes.ShouldNotBeNull();
        changes.ShouldContain("Before");
        changes.ShouldContain("After");
    }

    [Fact]
    public async Task The_list_pages_searches_and_puts_pinned_notes_first()
    {
        var client = await AsAdminAsync();
        await CreateAsync(client, "Alpha groceries");
        await CreateAsync(client, "Beta", content: "buy GROCERIES");
        await CreateAsync(client, "Gamma");
        await CreateAsync(client, "Pinned groceries", isPinned: true);

        var search = await client.GetEnvelopeAsync("/api/notes?search=groceries&pageSize=2&page=1&sort=title");
        search.Status.ShouldBe(HttpStatusCode.OK);
        search.Data.GetProperty("totalCount").GetInt32().ShouldBe(3);
        search.Data.GetProperty("totalPages").GetInt32().ShouldBe(2);
        var firstPage = search.Data.GetProperty("items").EnumerateArray().Select(item => item.GetProperty("title").GetString()).ToList();
        firstPage.ShouldBe(["Pinned groceries", "Alpha groceries"]);

        var secondPage = await client.GetEnvelopeAsync("/api/notes?search=groceries&pageSize=2&page=2&sort=title");
        secondPage.Data.GetProperty("items").EnumerateArray().Single().GetProperty("title").GetString().ShouldBe("Beta");

        var unpinned = await client.GetEnvelopeAsync("/api/notes?isPinned=false");
        unpinned.Data.GetProperty("totalCount").GetInt32().ShouldBe(3);
    }

    [Fact]
    public async Task The_list_clamps_an_oversized_page()
    {
        var client = await AsAdminAsync();

        var response = await client.GetEnvelopeAsync("/api/notes?pageSize=100000&page=-3");

        response.Status.ShouldBe(HttpStatusCode.OK);
        response.Data.GetProperty("pageSize").GetInt32().ShouldBe(100);
        response.Data.GetProperty("page").GetInt32().ShouldBe(1);
    }

    [Fact]
    public async Task Notes_require_a_signed_in_caller()
    {
        var response = await Anonymous().GetEnvelopeAsync("/api/notes");

        response.Status.ShouldBe(HttpStatusCode.Unauthorized);
        response.ErrorCode.ShouldBe("auth.unauthenticated");
    }

    [Fact]
    public async Task A_reader_can_list_but_not_write_or_delete()
    {
        await Factory.CreateUserAsync("reader@example.test", "reader-password-1", Permissions.Notes.Read);
        var admin = await AsAdminAsync();
        var id = await CreateAsync(admin, "Shared");

        var reader = Anonymous();
        var session = await reader.LoginAsync("reader@example.test", "reader-password-1");
        reader.DefaultRequestHeaders.Authorization = new("Bearer", session.AccessToken);

        (await reader.GetEnvelopeAsync("/api/notes")).Status.ShouldBe(HttpStatusCode.OK);

        var write = await reader.PostEnvelopeAsync("/api/notes", new { title = "Nope", content = (string?)null, isPinned = false });
        write.Status.ShouldBe(HttpStatusCode.Forbidden);
        write.ErrorCode.ShouldBe("auth.forbidden");

        (await reader.DeleteEnvelopeAsync($"/api/notes/{id}")).Status.ShouldBe(HttpStatusCode.Forbidden);
    }
}
