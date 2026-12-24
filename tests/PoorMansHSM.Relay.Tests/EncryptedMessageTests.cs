namespace PoorMansHSM.Relay.Tests;

public class EncryptedMessageTests
{
    [Theory]
    [InlineData("Ben")]
    [InlineData("jobb:mail")]
    [InlineData("Åsa 🔑")]
    public void Read_AcceptsEncryptedMessageUnchanged(string alias)
    {
        var text = TestMessages.Encrypted(alias);

        Assert.Equal(TextKind.Encrypted, EncryptedMessage.Read(text, out var message));
        Assert.Equal(alias, message!.KeyName);
        Assert.Equal(text, message.Text);
    }

    [Fact]
    public void Read_IgnoresSurroundingWhitespace()
    {
        var text = TestMessages.Encrypted();

        Assert.True(EncryptedMessage.TryParse($"  {text}\n", out var message));
        Assert.Equal(text, message.Text);
    }

    [Fact]
    public void Read_RecognizesPublicKey()
    {
        Assert.Equal(TextKind.PublicKey, EncryptedMessage.Read(TestMessages.PublicKey(), out var message));
        Assert.Null(message);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("See you at 18:30")]
    [InlineData("password:hunter22")]
    [InlineData("https://example.com")]
    public void Read_RejectsReadableText(string? text)
    {
        Assert.Equal(TextKind.Other, EncryptedMessage.Read(text, out var message));
        Assert.Null(message);
    }

    [Fact]
    public void Read_RejectsReadableTextInFrontOfEncryptedMessage()
    {
        Assert.False(EncryptedMessage.TryParse($"Hi!\n{TestMessages.Encrypted()}", out _));
        Assert.False(EncryptedMessage.TryParse(TestMessages.Encrypted(new string('a', 101)), out _));
    }

    [Fact]
    public void Read_RejectsTruncatedMessage()
    {
        Assert.False(EncryptedMessage.TryParse(TestMessages.Encrypted()[..^8], out _));
    }
}
