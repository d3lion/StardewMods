using System;

namespace StardewArmario;

public sealed class ModConfig
{
    /// <summary>Corazones con Robin para que mande el armario.</summary>
    public int Corazones { get; set; } = 4;

    /// <summary>Lo que cuesta otro armario en la carpintería.</summary>
    public int Precio { get; set; } = 2500;

    public void Normalize()
    {
        this.Corazones = Math.Clamp(this.Corazones, 0, 10);
        this.Precio = Math.Max(0, this.Precio);
    }
}
