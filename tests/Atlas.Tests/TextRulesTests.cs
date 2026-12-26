using Atlas.Models.Shared;
using Xunit;

namespace Atlas.Tests;

public class TextRulesTests
{
    [Theory]
    [InlineData("Blusa Torer0", "Blusa torero")]
    [InlineData("  BLUSA   PARA DAMA ", "Blusa para dama")]
    [InlineData("playera xg c0n cuello. MANGA larga", "Playera XG con cuello. Manga larga")]
    [InlineData("pantalón 501 3D", "Pantalón 501 3d")]
    [InlineData("paquete 100pzas", "Paquete 100pzas")]
    public void Sentence(string written, string expected) => Assert.Equal(expected, TextRules.Sentence(written));

    [Theory]
    [InlineData("BLUSA", "Blusa")]
    [InlineData("polo ralph lauren", "Polo Ralph Lauren")]
    [InlineData("h&m", "H&M")]
    [InlineData("GAP", "GAP")]
    [InlineData("blusa de dama", "Blusa de Dama")]
    public void Name(string written, string expected) => Assert.Equal(expected, TextRules.Name(written));

    [Fact]
    public void EmptyText() => Assert.Null(TextRules.Sentence("   "));
}
