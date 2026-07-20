using System.Threading;

namespace MVMaui.Services.Sync;

/// <summary>
/// Fachada usada pela tela de Sincronizacao: sabe onde fica guardada a data da ultima
/// sincronizacao, aciona o SyncOrchestrator, e so persiste a nova data/usuario se a
/// sincronizacao inteira deu certo. E o unico ponto que a ViewModel precisa conhecer.
/// </summary>
public class SyncService
{
	private const string ChaveDataUltimaAtualizacao = "DATAULTIMAATUALIZACAO";
	private const string ChaveCodUsuario = "CODUSUARIO";
	private const string DataInicialPadrao = "2000-01-01T00:00:00";

	private readonly SyncOrchestrator _orchestrator;
	private readonly ParametroSincronizacaoStore _parametros;

	public SyncService(SyncOrchestrator orchestrator, ParametroSincronizacaoStore parametros)
	{
		_orchestrator = orchestrator;
		_parametros = parametros;
	}

	public async Task<SyncResult> SincronizarAsync(int codUsuario, IProgress<SyncProgress>? progresso = null, CancellationToken cancellationToken = default)
	{
		var dataUltimaAtualizacao = await _parametros.ObterValorAsync(ChaveDataUltimaAtualizacao).ConfigureAwait(false) ?? DataInicialPadrao;

		var resultado = await _orchestrator.SincronizarAsync(codUsuario, dataUltimaAtualizacao, progresso, cancellationToken).ConfigureAwait(false);

		if (resultado.Sucedeu && resultado.DataServidor is { } dataServidor)
		{
			await _parametros.SalvarValorAsync(ChaveDataUltimaAtualizacao, dataServidor.ToString("yyyy-MM-ddTHH:mm:ss")).ConfigureAwait(false);
			await _parametros.SalvarValorAsync(ChaveCodUsuario, codUsuario.ToString()).ConfigureAwait(false);
		}

		return resultado;
	}
}
