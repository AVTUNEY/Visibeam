using System.Text;
using Visibeam.Domain.Branding;

namespace Visibeam.Domain.Tests.Branding;

public sealed class LogoImageTests
{
    private const string Png = "iVBORw0KGgoAAAANSUhEUgAAABgAAAAQCAIAAACDRijCAAAAGUlEQVR4nGNgKHxMHTRq0KhBowaNGkQZAgBkJv4Q0qEFZQAAAABJRU5ErkJggg==";

    private const string Jpeg =
        "/9j/4AAQSkZJRgABAQAASABIAAD/4QBMRXhpZgAATU0AKgAAAAgAAYdpAAQAAAABAAAAGgAAAAAAA6ABAAMAAAABAAEAAKACAAQAAAABAAAAGKADAAQAAAABAAAAEAAAAA"
        + "D/7QA4UGhvdG9zaG9wIDMuMAA4QklNBAQAAAAAAAA4QklNBCUAAAAAABDUHYzZjwCyBOmACZjs+EJ+/8AAEQgAEAAYAwEiAAIRAQMRAf/EAB8AAAEFAQEBAQEBAAAAAAAA"
        + "AAABAgMEBQYHCAkKC//EALUQAAIBAwMCBAMFBQQEAAABfQECAwAEEQUSITFBBhNRYQcicRQygZGhCCNCscEVUtHwJDNicoIJChYXGBkaJSYnKCkqNDU2Nzg5OkNERUZHSE"
        + "lKU1RVVldYWVpjZGVmZ2hpanN0dXZ3eHl6g4SFhoeIiYqSk5SVlpeYmZqio6Slpqeoqaqys7S1tre4ubrCw8TFxsfIycrS09TV1tfY2drh4uPk5ebn6Onq8fLz9PX29/j5"
        + "+v/EAB8BAAMBAQEBAQEBAQEAAAAAAAABAgMEBQYHCAkKC//EALURAAIBAgQEAwQHBQQEAAECdwABAgMRBAUhMQYSQVEHYXETIjKBCBRCkaGxwQkjM1LwFWJy0QoWJDThJf"
        + "EXGBkaJicoKSo1Njc4OTpDREVGR0hJSlNUVVZXWFlaY2RlZmdoaWpzdHV2d3h5eoKDhIWGh4iJipKTlJWWl5iZmqKjpKWmp6ipqrKztLW2t7i5usLDxMXGx8jJytLT1NXW"
        + "19jZ2uLj5OXm5+jp6vLz9PX29/j5+v/bAEMAAgICAgICAwICAwUDAwMFBgUFBQUGCAYGBgYGCAoICAgICAgKCgoKCgoKCgwMDAwMDA4ODg4ODw8PDw8PDw8PD//bAEMBAg"
        + "ICBAQEBwQEBxALCQsQEBAQEBAQEBAQEBAQEBAQEBAQEBAQEBAQEBAQEBAQEBAQEBAQEBAQEBAQEBAQEBAQEP/dAAQAAv/aAAwDAQACEQMRAD8A+b6KKK/0wP8APcKKKKAP"
        + "/9k=";

    private const string Webp = "UklGRkYAAABXRUJQVlA4IDoAAAAwAwCdASoYABAAPpE4l0eloyIhMAgAsBIJQA7AH4AAIRQAAP7rjl//+cSx1O70g//+YJX5Buv+gAAA";
    private const string LosslessWebp = "UklGRhwAAABXRUJQVlA4TBAAAAAvF8ADAAfQuOh4/wMR0f8A";

    [Theory]
    [InlineData(Png, "image/png")]
    [InlineData(Jpeg, "image/jpeg")]
    [InlineData(Webp, "image/webp")]
    [InlineData(LosslessWebp, "image/webp")]
    public void Pictures_AreRecognisedByTheirContent(string file, string type)
    {
        var image = LogoImage.Read(Convert.FromBase64String(file));

        Assert.NotNull(image);
        Assert.Equal((type, 24, 16), (image.ContentType, image.Width, image.Height));
        Assert.Equal(image.Content, LogoImage.Read(image.Content)!.Content);
    }

    [Theory]
    [InlineData(Png)]
    [InlineData(Jpeg)]
    [InlineData(Webp)]
    public void WhatFollowsThePicture_IsCutOff(string file)
    {
        const string script = "<script>alert(1)</script>";
        var picture = Convert.FromBase64String(file);

        var image = LogoImage.Read([.. picture, .. Encoding.ASCII.GetBytes(script)]);

        Assert.NotNull(image);
        Assert.DoesNotContain(script, Encoding.Latin1.GetString(image.Content), StringComparison.Ordinal);
    }

    [Fact]
    public void Remarks_AreRemoved()
    {
        var image = LogoImage.Read(Convert.FromBase64String(Jpeg))!;

        Assert.DoesNotContain("Exif", Encoding.Latin1.GetString(image.Content), StringComparison.Ordinal);
        Assert.DoesNotContain("Photoshop", Encoding.Latin1.GetString(image.Content), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("<svg xmlns='http://www.w3.org/2000/svg' width='24' height='24'><script>alert(1)</script></svg>")]
    [InlineData("<?xml version='1.0'?><svg/>")]
    [InlineData("<html><body>hello</body></html>")]
    [InlineData("GIF89a........................")]
    [InlineData("")]
    public void AnythingElse_IsRefused(string content) => Assert.Null(LogoImage.Read(Encoding.UTF8.GetBytes(content)));

    [Theory]
    [InlineData(Png)]
    [InlineData(Jpeg)]
    [InlineData(Webp)]
    [InlineData(LosslessWebp)]
    public void BrokenFiles_AreRefusedWithoutAFault(string file)
    {
        var picture = Convert.FromBase64String(file);
        for (var length = 0; length < picture.Length - 4; length++)
        {
            Assert.Null(LogoImage.Read(picture.AsSpan(0, length)));
        }

        for (var index = 0; index < picture.Length; index++)
        {
            var changed = picture.ToArray();
            changed[index] ^= 0xFF;
            _ = LogoImage.Read(changed);
        }

        picture[18] ^= 0xFF;
        Assert.True(file != Png || LogoImage.Read(picture) is null);
    }

    [Fact]
    public void LargeFiles_AreRefused() =>
        Assert.Null(LogoImage.Read([.. Convert.FromBase64String(Png), .. new byte[LogoImage.MostBytes]]));
}
