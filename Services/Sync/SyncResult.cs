namespace MVMaui.Services.Sync;

/// <summary>Resultado de uma sincronizacao completa (todas as tabelas).</summary>
public class SyncResult
{
	public bool Sucedeu { get; private init; }
	public DateTime? DataServidor { get; private init; }
	public int TotalLinhasSincronizadas { get; private init; }
	public IReadOnlyList<string> Erros { get; private init; } = Array.Empty<string>();

	public static SyncResult SemNada(DateTime dataServidor) =>
		new() { Sucedeu = true, DataServidor = dataServidor };

	public static SyncResult Sucesso(DateTime dataServidor, int totalLinhas) =>
		new() { Sucedeu = true, DataServidor = dataServidor, TotalLinhasSincronizadas = totalLinhas };

	public static SyncResult ComErros(IReadOnlyList<string> erros) =>
		new() { Sucedeu = false, Erros = erros };
}
