using Avalonia.Data.Converters;
using Avalonia.Media;

namespace ue4ss_tool;

/// <summary>XAML에서 x:Static 으로 참조하는 값 변환기 모음.</summary>
public static class Converters
{
    private static readonly IBrush Ue5Brush = new SolidColorBrush(Color.Parse("#6E4FE0")).ToImmutable();
    private static readonly IBrush Ue4Brush = new SolidColorBrush(Color.Parse("#2563EB")).ToImmutable();
    private static readonly IBrush Ue3Brush = new SolidColorBrush(Color.Parse("#6B7280")).ToImmutable();
    private static readonly IBrush Ue4ssBrush = new SolidColorBrush(Color.Parse("#2E7D32")).ToImmutable();
    private static readonly IBrush Ue4ssOffBrush = new SolidColorBrush(Color.Parse("#B7791F")).ToImmutable();
    private static readonly IBrush Ue4ssBrokenBrush = new SolidColorBrush(Color.Parse("#C2410C")).ToImmutable();
    private static readonly IBrush AntiCheatBrush = new SolidColorBrush(Color.Parse("#C62828")).ToImmutable();
    private static readonly IBrush UnknownBrush = new SolidColorBrush(Color.Parse("#9AA0A6")).ToImmutable();

    /// <summary>배지 종류 → 배경색.</summary>
    public static readonly IValueConverter TagBrush =
        new FuncValueConverter<TagKind, IBrush>(kind => kind switch
        {
            TagKind.UE5         => Ue5Brush,         // 보라
            TagKind.UE4         => Ue4Brush,         // 파랑
            TagKind.UE3         => Ue3Brush,         // 짙은 회색
            TagKind.Ue4ss       => Ue4ssBrush,       // 초록
            TagKind.Ue4ssOff    => Ue4ssOffBrush,    // 황토
            TagKind.Ue4ssBroken => Ue4ssBrokenBrush, // 주황
            TagKind.AntiCheat   => AntiCheatBrush,   // 빨강
            _                   => UnknownBrush,     // 회색
        });
}
