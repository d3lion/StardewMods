using StardewModdingAPI.Utilities;

namespace StardewMovil;

public sealed class ModConfig
{
    public KeybindList AbrirMovil { get; set; } = KeybindList.Parse("P");
    public int IconoX { get; set; } = 16;
    public int IconoY { get; set; } = 16;
}
