using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace RealtimeFormApp;

public class CarroModel
{
    [Required]
    public string? Marca { get; set; }

    [Required]
    public string? Modelo { get; set; }

    [Required, Range(1900, 2100)]
    public int? Ano { get; set; }

    [Required, Range(0, 2000000)]
    public int? Quilometragem { get; set; }

    [Required]
    public List<string> NotasCondicao { get; set; } = [];

    [ValidateComplexType]
    public StatusPneus Pneus { get; set; } = new();
}

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum StatusPneu { NecessitaSubstituicao, Gasto, Bom, Novo }

public class StatusPneus
{
    [Required]
    public StatusPneu? DianteiraEsquerda { get; set; }

    [Required]
    public StatusPneu? DianteiraDireita { get; set; }

    [Required]
    public StatusPneu? TraseiraEsquerda { get; set; }

    [Required]
    public StatusPneu? TraseiraDireita { get; set; }
}