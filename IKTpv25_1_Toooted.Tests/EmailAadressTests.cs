using IKTpv25_1_Toooted;
using Xunit;

namespace IKTpv25_1_Toooted.Tests;

// E-posti aadressi kontroll (kasutab ArveTeenus enne tšeki saatmist)
public class EmailAadressTests
{
    [Theory]
    [InlineData("ostja@pood.ee")]
    [InlineData("eesnimi.perenimi@gmail.com")]
    [InlineData("  ostja@pood.ee  ")]
    public void OnKorrektneAadress_OigeAadress_TagastabTrue(string aadress)
    {
        Assert.True(EmailSeaded.OnKorrektneAadress(aadress));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    [InlineData("pole-aadress")]
    [InlineData("ostja@")]
    [InlineData("@pood.ee")]
    [InlineData("ostja@pood")]   // domeenis peab olema punkt
    public void OnKorrektneAadress_ValeAadress_TagastabFalse(string? aadress)
    {
        Assert.False(EmailSeaded.OnKorrektneAadress(aadress));
    }
}
