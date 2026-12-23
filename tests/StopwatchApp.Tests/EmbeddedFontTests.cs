using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;

namespace StopwatchApp.Tests;

/// <summary>Pretendard가 시스템 설치 여부와 관계없이 앱 리소스에서 로드되는지 확인한다.</summary>
public class EmbeddedFontTests
{
    private static readonly FontFamily Pretendard = LoadFont();

    [Theory]
    [InlineData(400, "Regular")]
    [InlineData(500, "Medium")]
    [InlineData(600, "SemiBold")]
    [InlineData(700, "Bold")]
    public void EachWeight_LoadsFromAppResource(int weight, string fileSuffix)
    {
        var typeface = new Typeface(
            Pretendard, FontStyles.Normal, FontWeight.FromOpenTypeWeight(weight), FontStretches.Normal);

        Assert.True(typeface.TryGetGlyphTypeface(out var glyphs));
        Assert.EndsWith($"pretendard-{fileSuffix}.otf", glyphs.FontUri.ToString(), StringComparison.OrdinalIgnoreCase);
        Assert.Equal(StyleSimulations.None, glyphs.StyleSimulations);
        Assert.True(glyphs.CharacterToGlyphMap.ContainsKey('가'));
    }

    [Fact]
    public void TabularNumerals_AllDigitsHaveSameWidth()
    {
        var (proportional, tabular) = Sta.Run(() => (
            DigitWidths(FontNumeralAlignment.Normal), DigitWidths(FontNumeralAlignment.Tabular)));

        // 기본 숫자는 폭이 서로 달라야 Tabular 적용 여부를 실제로 검증한 것이 된다.
        Assert.True(proportional.Max() - proportional.Min() > 1);
        Assert.Equal(tabular.Min(), tabular.Max(), precision: 3);
    }

    private static double[] DigitWidths(FontNumeralAlignment alignment) =>
        Enumerable.Range(0, 10).Select(digit =>
        {
            var text = new TextBlock
            {
                FontFamily = Pretendard,
                FontSize = 100,
                Text = new string((char)('0' + digit), 10),
                UseLayoutRounding = false,
            };
            Typography.SetNumeralAlignment(text, alignment);
            text.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
            return text.DesiredSize.Width;
        }).ToArray();

    // 앱이 실제로 쓰는 App.xaml의 리소스를 그대로 검증한다.
    private static FontFamily LoadFont() => Sta.Run(() =>
    {
        var app = new App();
        app.InitializeComponent();
        return (FontFamily)app.Resources["Font.Default"];
    });
}
