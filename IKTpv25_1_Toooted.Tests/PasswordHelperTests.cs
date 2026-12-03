using IKTpv25_1_Toooted;
using Xunit;

namespace IKTpv25_1_Toooted.Tests;

public class PasswordHelperTests
{
    [Fact]
    public void Hash_Parool_EiSalvestaParooliEnnast()
    {
        string rasi = PasswordHelper.Hash("salajane");

        Assert.NotEqual("salajane", rasi);
        Assert.DoesNotContain("salajane", rasi);
    }

    [Fact]
    public void Verify_OigeParool_TagastabTrue()
    {
        string rasi = PasswordHelper.Hash("salajane");

        Assert.True(PasswordHelper.Verify("salajane", rasi));
    }

    [Fact]
    public void Verify_ValeParool_TagastabFalse()
    {
        string rasi = PasswordHelper.Hash("salajane");

        Assert.False(PasswordHelper.Verify("Salajane", rasi));   // suur S
    }

    [Fact]
    public void Hash_SamaParoolKahesti_AnnabErinevadRasid()
    {
        string rasi1 = PasswordHelper.Hash("salajane");
        string rasi2 = PasswordHelper.Hash("salajane");

        // BCrypt lisab igale räsile juhusliku "soola"
        Assert.NotEqual(rasi1, rasi2);
    }

    [Theory]
    [InlineData("admin123")]
    [InlineData("pikk parool tühikutega")]
    [InlineData("õäöü-ÕÄÖÜ")]
    public void Verify_EriParoolid_OigeSobib(string parool)
    {
        string rasi = PasswordHelper.Hash(parool);

        Assert.True(PasswordHelper.Verify(parool, rasi));
        Assert.False(PasswordHelper.Verify(parool + "x", rasi));
    }

    [Fact]
    public void Verify_TuhiParool_EiSobi()
    {
        string rasi = PasswordHelper.Hash("salajane");

        Assert.False(PasswordHelper.Verify("", rasi));
    }
}
