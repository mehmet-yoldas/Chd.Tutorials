namespace Chd.UnitTest.Common;

public class PasswordHashTests
{
    [Fact]
    public void ToPasswordHash_ReturnsDifferentHashThanPassword()
    {
        string password = "MyPassword123";

        Assert.NotEqual(password, password.ToPasswordHash());
    }

    [Fact]
    public void VerifyPasswordHash_CorrectPassword_ReturnsTrue()
    {
        string hash = "MyPassword123".ToPasswordHash();

        Assert.True("MyPassword123".VerifyPasswordHash(hash));
    }

    [Fact]
    public void VerifyPasswordHash_WrongPassword_ReturnsFalse()
    {
        string hash = "MyPassword123".ToPasswordHash();

        Assert.False("WrongPassword".VerifyPasswordHash(hash));
    }

    [Fact]
    public void ToPasswordHash_SamePassword_ReturnsDifferentHashes()
    {
        Assert.NotEqual("MyPassword123".ToPasswordHash(), "MyPassword123".ToPasswordHash());
    }

    [Theory]
    [InlineData("garbage")]
    [InlineData("AQID")]
    [InlineData("")]
    [InlineData(null)]
    public void VerifyPasswordHash_GarbageHash_ReturnsFalse(string? hash)
    {
        Assert.False("MyPassword123".VerifyPasswordHash(hash!));
    }
}
