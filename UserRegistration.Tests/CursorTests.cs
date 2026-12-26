using MongoDB.Bson;
using UserRegistration.Services;
using Xunit;

namespace UserRegistration.Tests;

public class CursorTests
{
    private static readonly string Id = ObjectId.GenerateNewId().ToString();

    [Fact]
    public void Round_trips_a_position()
    {
        var sentAt = new DateTime(2026, 3, 14, 9, 26, 53, DateTimeKind.Utc);

        var ok = Cursor.TryDecode(Cursor.Encode(sentAt, Id), out var decodedAt, out var decodedId);

        Assert.True(ok);
        Assert.Equal(sentAt.Ticks, decodedAt.Ticks);
        Assert.Equal(DateTimeKind.Utc, decodedAt.Kind);
        Assert.Equal(Id, decodedId);
    }

    [Fact]
    public void Keeps_sub_millisecond_precision()
    {
        var sentAt = new DateTime(638_000_000_000_123_456, DateTimeKind.Utc);

        Assert.True(Cursor.TryDecode(Cursor.Encode(sentAt, Id), out var decodedAt, out _));
        Assert.Equal(sentAt.Ticks, decodedAt.Ticks);
    }

    [Fact]
    public void Produces_url_safe_output()
    {
        var cursor = Cursor.Encode(DateTime.UtcNow, Id);

        Assert.DoesNotContain('+', cursor);
        Assert.DoesNotContain('/', cursor);
        Assert.DoesNotContain('=', cursor);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Rejects_a_missing_cursor(string? cursor)
    {
        Assert.False(Cursor.TryDecode(cursor, out _, out _));
    }

    [Fact]
    public void Rejects_text_that_is_not_base64()
    {
        Assert.False(Cursor.TryDecode("!!!not base64!!!", out _, out _));
    }

    [Fact]
    public void Rejects_another_version()
    {
        Assert.False(Cursor.TryDecode(Encode($"v2|{DateTime.UtcNow.Ticks}|{Id}"), out _, out _));
    }

    [Fact]
    public void Rejects_the_wrong_number_of_parts()
    {
        Assert.False(Cursor.TryDecode(Encode($"v1|{DateTime.UtcNow.Ticks}"), out _, out _));
        Assert.False(Cursor.TryDecode(Encode($"v1|{DateTime.UtcNow.Ticks}|{Id}|extra"), out _, out _));
    }

    [Fact]
    public void Rejects_ticks_that_are_not_a_number()
    {
        Assert.False(Cursor.TryDecode(Encode($"v1|yesterday|{Id}"), out _, out _));
    }

    [Fact]
    public void Rejects_ticks_outside_the_representable_range()
    {
        Assert.False(Cursor.TryDecode(Encode($"v1|-1|{Id}"), out _, out _));
        Assert.False(Cursor.TryDecode(Encode($"v1|{long.MaxValue}|{Id}"), out _, out _));
    }

    [Fact]
    public void Rejects_an_id_that_is_not_an_object_id()
    {
        Assert.False(Cursor.TryDecode(Encode($"v1|{DateTime.UtcNow.Ticks}|not-an-id"), out _, out _));
    }

    [Fact]
    public void Leaves_outputs_empty_when_it_refuses_a_cursor()
    {
        Assert.False(Cursor.TryDecode("rubbish", out var sentAt, out var id));
        Assert.Equal(default, sentAt);
        Assert.Equal(string.Empty, id);
    }

    private static string Encode(string payload) =>
        Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes(payload))
            .TrimEnd('=').Replace('+', '-').Replace('/', '_');
}
