using SQLite;

namespace MVMaui.Models;

/// <summary>
/// Armazenamento local chave/valor para parametros de sincronizacao (ex: data da ultima
/// atualizacao). Equivalente simplificado da AFV_PARAMETRO_SINCRONIZACAO do app de referencia.
/// </summary>
public class ParametroSincronizacao
{
	[PrimaryKey]
	public string Chave { get; set; } = string.Empty;

	public string Valor { get; set; } = string.Empty;
}
