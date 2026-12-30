namespace DesktopMediaPlayer.Contracts;

/// <summary>Phase C-2 HDR tone-mapping modes. Auto = mpv default (tone-mapping=auto).</summary>
public enum ToneMappingMode
{
    Auto = 0,
    Bt2390 = 1,
    Spline = 2,
    Reinhard = 3,
    Clip = 4,
}
