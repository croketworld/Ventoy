using Ventoy2026.SupportIso;
using Xunit;

namespace Ventoy2026.Tests.Support;

public sealed class KernelParametersTests
{
    [Fact]
    public void ReadsWhatTheBootMenuGives()
    {
        var parameters = new KernelParameters("quiet rdinit=/init ventoy_ver=1.1.19 croket_lang=es_ES");

        Assert.Equal("1.1.19", parameters.VentoyVersion);
        Assert.True(parameters.IsSpanish);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("quiet ventoy_ver= croket_lang=")]
    public void WithoutThem_ThereIsNoVersionAndTheLanguageIsEnglish(string? commandLine)
    {
        var parameters = new KernelParameters(commandLine);

        Assert.Null(parameters.VentoyVersion);
        Assert.False(parameters.IsSpanish);
    }
}
