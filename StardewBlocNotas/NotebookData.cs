using System.Collections.Generic;

namespace StardewBlocNotas;

public sealed class NotebookData
{
    public List<string> Pages { get; set; } = new();
    public int CurrentPage { get; set; }

    /// <summary>Momento del último cambio de texto (ticks UTC). Es 0 en las notas de las versiones 1.0.</summary>
    public long Updated { get; set; }

    public bool Shared { get; set; } = true;

    public bool HasText() => this.Pages.Exists(page => page.Trim().Length > 0);

    /// <summary>Garantiza al menos una página y un índice válido, aunque el archivo se haya editado a mano.</summary>
    public void Normalize()
    {
        this.Pages ??= new();
        for (int i = 0; i < this.Pages.Count; i++)
            this.Pages[i] = (this.Pages[i] ?? "").Replace("\r\n", "\n").Replace('\r', '\n');
        if (this.Pages.Count == 0)
            this.Pages.Add("");
        this.CurrentPage = System.Math.Clamp(this.CurrentPage, 0, this.Pages.Count - 1);
    }
}
