using System;

namespace StardewRiego;

public sealed class ModConfig
{
    /// <summary>Lo que cobra Robin en oro.</summary>
    public int Precio { get; set; } = 50000;

    /// <summary>Los lingotes de iridio que pide además.</summary>
    public int LingotesDeIridio { get; set; } = 50;

    /// <summary>Dibuja las tuberías. Sin ellas riega igual.</summary>
    public bool MostrarTuberias { get; set; } = true;

    /// <summary>Cuánto se ven las tuberías, de 0 (nada) a 100 (del todo).</summary>
    public int OpacidadTuberias { get; set; } = 10;

    public void Normalize()
    {
        this.Precio = Math.Max(0, this.Precio);
        this.LingotesDeIridio = Math.Clamp(this.LingotesDeIridio, 0, 999);
        this.OpacidadTuberias = Math.Clamp(this.OpacidadTuberias, 0, 100);
    }
}
