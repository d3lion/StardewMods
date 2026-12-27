namespace LandauEngineer;

/// <summary>Parte de la API del mod Bloc de Notas que usa el móvil.</summary>
public interface IBlocNotasApi
{
    void Open();
    bool AddPage(string text);
    void SetIconHidden(bool hidden);
}
