namespace PoorMansHSM.Domain.Tests;

public class AliasedPayloadTests
{
    [Theory]
    [InlineData("mykey:QUJD", "mykey", "QUJD")]
    [InlineData("jobb:mail:QUJD==", "jobb:mail", "QUJD==")]
    [InlineData("  my key : QUJD \n", "my key", "QUJD")]
    public void TryParse_ShouldSplitAliasAndData(string text, string expectedAlias, string expectedData)
    {
        Assert.True(AliasedPayload.TryParse(text, out var alias, out var data));
        Assert.Equal(expectedAlias, alias);
        Assert.Equal(expectedData, data);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("QUJD")]
    [InlineData(":QUJD")]
    [InlineData("mykey:")]
    [InlineData("mykey: ")]
    public void TryParse_ShouldRejectIncompleteText(string? text)
    {
        Assert.False(AliasedPayload.TryParse(text, out _, out _));
    }
}
