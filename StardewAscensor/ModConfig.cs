using System;

namespace StardewAscensor;

public sealed class ModConfig
{
    /// <summary>Lo que cobra Robin en oro.</summary>
    public int Precio { get; set; } = 25000;

    /// <summary>Los lingotes de iridio que pide además.</summary>
    public int LingotesDeIridio { get; set; } = 10;

    /// <summary>Si valen las paradas a las que ha llegado cualquiera de la granja, como en la mina normal, o solo las tuyas.</summary>
    public bool ParadasCompartidas { get; set; } = true;

    public void Normalize()
    {
        this.Precio = Math.Max(0, this.Precio);
        this.LingotesDeIridio = Math.Clamp(this.LingotesDeIridio, 0, 999);
    }
}