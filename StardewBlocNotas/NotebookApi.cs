using System;

namespace StardewBlocNotas;

/// <summary>API para otros mods. SMAPI la enlaza por nombre de método: no cambiar las firmas.</summary>
public sealed class NotebookApi
{
    private readonly Action OpenNotebook;
    private readonly Func<string, bool> AddNote;
    private readonly Action<bool> HideIcon;

    internal NotebookApi(Action open, Func<string, bool> addPage, Action<bool> hideIcon)
    {
        this.OpenNotebook = open;
        this.AddNote = addPage;
        this.HideIcon = hideIcon;
    }

    public void Open() => this.OpenNotebook();

    /// <summary>Añade una página al final. Devuelve false si el bloc está lleno.</summary>
    public bool AddPage(string text) => this.AddNote(text);

    public void SetIconHidden(bool hidden) => this.HideIcon(hidden);
}
