using MongoDB.Bson;
using MongoDB.Driver;
using UserRegistration.Models;
using UserRegistration.Services;
using Xunit;

namespace UserRegistration.Tests;

[Collection(nameof(MongoCollection))]
public class MessageServiceTests
{
    private readonly MongoFixture _fixture;
    private readonly MessageService _messages;

    public MessageServiceTests(MongoFixture fixture)
    {
        _fixture = fixture;
        _messages = fixture.NewMessageService();
    }

    private static string NewConversation() => ObjectId.GenerateNewId().ToString();

    [Fact]
    public async Task Stores_a_message()
    {
        var conversation = NewConversation();

        var stored = await _messages.AppendAsync(conversation, "sazzad", "hello", "c1", null);

        Assert.NotNull(stored.Id);
        Assert.Equal("hello", stored.Text);
        Assert.Equal(conversation, stored.ConversationId);
    }

    [Fact]
    public async Task A_retried_send_returns_the_first_message_instead_of_duplicating_it()
    {
        var conversation = NewConversation();

        var first = await _messages.AppendAsync(conversation, "sazzad", "hello", "retry-1", null);
        var second = await _messages.AppendAsync(conversation, "sazzad", "hello", "retry-1", null);

        Assert.Equal(first.Id, second.Id);

        var count = await _fixture.Messages().CountDocumentsAsync(
            Builders<Message>.Filter.Eq(x => x.ConversationId, conversation));

        Assert.Equal(1, count);
    }

    [Fact]
    public async Task A_retry_keeps_the_text_that_was_stored_first()
    {
        var conversation = NewConversation();

        await _messages.AppendAsync(conversation, "sazzad", "original", "retry-2", null);
        var second = await _messages.AppendAsync(conversation, "sazzad", "edited", "retry-2", null);

        Assert.Equal("original", second.Text);
    }

    [Fact]
    public async Task The_same_client_id_in_another_conversation_is_a_different_message()
    {
        var first = NewConversation();
        var second = NewConversation();

        var a = await _messages.AppendAsync(first, "sazzad", "hello", "shared", null);
        var b = await _messages.AppendAsync(second, "sazzad", "hello", "shared", null);

        Assert.NotEqual(a.Id, b.Id);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task Generates_a_client_id_when_the_caller_sends_none(string? clientMessageId)
    {
        var conversation = NewConversation();

        var stored = await _messages.AppendAsync(
            conversation, "sazzad", "hello", clientMessageId, null);

        Assert.False(string.IsNullOrWhiteSpace(stored.ClientMessageId));
    }

    [Fact]
    public async Task Two_sends_without_a_client_id_both_store()
    {
        var conversation = NewConversation();

        await _messages.AppendAsync(conversation, "sazzad", "one", null, null);
        await _messages.AppendAsync(conversation, "sazzad", "two", null, null);

        var count = await _fixture.Messages().CountDocumentsAsync(
            Builders<Message>.Filter.Eq(x => x.ConversationId, conversation));

        Assert.Equal(2, count);
    }

    [Fact]
    public async Task History_returns_newest_first_and_pages_with_a_cursor()
    {
        var conversation = NewConversation();

        for (var index = 0; index < 5; index++)
            await _messages.AppendAsync(conversation, "sazzad", $"m{index}", $"h{index}", null);

        var first = await _messages.HistoryAsync(conversation, 2, null);

        Assert.Equal(2, first.Items.Count);
        Assert.True(first.HasMore);
        Assert.NotNull(first.NextCursor);
        Assert.Equal("m4", first.Items[0].Text);

        var second = await _messages.HistoryAsync(conversation, 2, first.NextCursor);

        Assert.Equal(2, second.Items.Count);
        Assert.Equal("m2", second.Items[0].Text);

        var seen = first.Items.Concat(second.Items).Select(x => x.Id).ToList();

        Assert.Equal(seen.Count, seen.Distinct().Count());
    }

    [Fact]
    public async Task History_reports_no_more_on_the_last_page()
    {
        var conversation = NewConversation();

        await _messages.AppendAsync(conversation, "sazzad", "only", "single", null);

        var page = await _messages.HistoryAsync(conversation, 10, null);

        Assert.False(page.HasMore);
        Assert.Null(page.NextCursor);
    }

    [Fact]
    public async Task Since_walks_forward_from_a_cursor_without_repeating()
    {
        var conversation = NewConversation();

        await _messages.AppendAsync(conversation, "sazzad", "before", "s0", null);

        var start = await _messages.SinceAsync([conversation], 10, null);

        Assert.Single(start.Items);

        await _messages.AppendAsync(conversation, "sazzad", "after", "s1", null);

        var next = await _messages.SinceAsync([conversation], 10, start.NextCursor);

        Assert.Single(next.Items);
        Assert.Equal("after", next.Items[0].Text);
    }

    [Fact]
    public async Task Since_returns_nothing_when_the_caller_is_in_no_conversations()
    {
        var page = await _messages.SinceAsync([], 10, null);

        Assert.Empty(page.Items);
        Assert.False(page.HasMore);
    }

    [Fact]
    public async Task A_malformed_cursor_is_rejected_rather_than_ignored()
    {
        var conversation = NewConversation();

        await Assert.ThrowsAsync<FormatException>(
            () => _messages.HistoryAsync(conversation, 10, "not-a-cursor"));
    }

    [Fact]
    public async Task Page_size_is_capped()
    {
        var conversation = NewConversation();

        for (var index = 0; index < 3; index++)
            await _messages.AppendAsync(conversation, "sazzad", $"m{index}", $"cap{index}", null);

        var page = await _messages.HistoryAsync(conversation, 10_000, null);

        Assert.True(page.Items.Count <= MessageService.MaxPageSize);
    }
}
