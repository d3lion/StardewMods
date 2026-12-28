using System;
using StardewModdingAPI.Utilities;

namespace StardewPermiso;

public sealed class ModConfig
{
    public KeybindList PedirPaso { get; set; } = KeybindList.Parse("B");

    /// <summary>Segundos que espera apartado antes de volver a su sitio.</summary>
    public int Segundos { get; set; } = 6;

    public void Normalize() => this.Segundos = Math.Clamp(this.Segundos, 2, 60);
}
