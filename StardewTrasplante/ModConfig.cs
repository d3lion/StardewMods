using System;

namespace StardewTrasplante;

public sealed class ModConfig
{
    /// <summary>Energía por planta con nivel 0 de Agricultura. Cada nivel la reduce un 5 %.</summary>
    public float EnergiaPorPlanta { get; set; } = 4f;

    public int Precio { get; set; } = 2000;

    /// <summary>Nivel de Agricultura con el que Pierre lo pone a la venta.</summary>
    public int NivelAgricultura { get; set; } = 3;

    /// <summary>Evita valores imposibles si el archivo se ha editado a mano.</summary>
    public void Normalize()
    {
        this.EnergiaPorPlanta = float.IsFinite(this.EnergiaPorPlanta) ? Math.Max(0f, this.EnergiaPorPlanta) : 4f;
        this.Precio = Math.Max(0, this.Precio);
        this.NivelAgricultura = Math.Clamp(this.NivelAgricultura, 0, 10);
    }
}
