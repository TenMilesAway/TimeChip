using UnityEngine;

internal static class KitchenUi
{
    internal static readonly Color Cocoa = Rgb(0x643B29);
    internal static readonly Color Copper = Rgb(0x9C5029);
    internal static readonly Color Paper = Rgb(0xFFF7DD);
    internal static readonly Color Jade = Rgb(0x207565);
    internal static readonly Color Red = Rgb(0xB34128);
    internal static Color Rgb(int n) => new Color32((byte)(n >> 16), (byte)(n >> 8), (byte)n, 255);
}
