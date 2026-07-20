using MVMaui.Data;
using MVMaui.Models;

namespace MVMaui.Services;

/// <summary>
/// Regra de negocio de autenticacao. Hoje autentica contra o usuario salvo localmente
/// (o modelo do app de referencia tambem autentica localmente primeiro, contra o que
/// foi sincronizado do servidor anteriormente). Quando o modulo de Sincronizacao existir,
/// o fluxo de "usuario novo, ainda sem dado local" entra aqui.
/// </summary>
public class UsuarioService
{
	private readonly DatabaseService _databaseService;

	public UsuarioService(DatabaseService databaseService)
	{
		_databaseService = databaseService;
	}

	public async Task<Usuario?> AutenticarAsync(string login, string senha)
	{
		if (string.IsNullOrWhiteSpace(login) || string.IsNullOrWhiteSpace(senha))
			return null;

		return await _databaseService.BuscarUsuarioAsync(login.Trim(), senha);
	}
}
