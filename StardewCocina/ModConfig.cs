using System;

namespace StardewCocina;

public sealed class ModConfig
{
    /// <summary>Oro que cobra Robin, además de los materiales.</summary>
    public int Precio { get; set; } = 10000;

    /// <summary>Días que tarda en construirla.</summary>
    public int Dias { get; set; } = 2;

    /// <summary>Si también se cocina con lo que haya en la nevera de casa.</summary>
    public bool UsarNeveraDeCasa { get; set; } = true;

    public void Normalize()
    {
        this.Precio = Math.Max(0, this.Precio);
        this.Dias = Math.Clamp(this.Dias, 0, 28);
    }
}
