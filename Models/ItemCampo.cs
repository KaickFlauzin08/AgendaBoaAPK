using CommunityToolkit.Mvvm.ComponentModel;

namespace AgendaBoaAPK.Models;

// Uma linha da lista com caixinha (status, campo principal ou campo do segmento)
public partial class ItemCampo : ObservableObject
{
    public string Texto { get; set; } = "";
    public string Subtexto { get; set; } = "";     // ex.: "data", "texto", "hora"
    public string Badge { get; set; } = "";        // "Top" ou "Pro"
    public bool Esmaecido { get; set; }            // letra cinza clara (opção menos usada)
    public bool Personalizado { get; set; }        // criado pelo usuário no botão de ideia

    [ObservableProperty] private bool _marcado;

    public bool TemSubtexto => Subtexto.Length > 0;
    public bool TemBadgeTop => Badge == "Top";
    public bool TemBadgePro => Badge == "Pro";

    public ItemCampo() { }
    public ItemCampo(string texto, bool marcado, string subtexto = "", string badge = "", bool esmaecido = false)
    {
        Texto = texto; Marcado = marcado; Subtexto = subtexto; Badge = badge; Esmaecido = esmaecido;
    }
}

// Formato simples para guardar no banco (JSON)
public class ItemCampoSalvo
{
    public string Texto { get; set; } = "";
    public string Subtexto { get; set; } = "";
    public string Badge { get; set; } = "";
    public bool Esmaecido { get; set; }
    public bool Personalizado { get; set; }
    public bool Marcado { get; set; }
}
