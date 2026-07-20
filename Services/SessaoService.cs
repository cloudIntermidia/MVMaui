using MVMaui.Models;

namespace MVMaui.Services;

/// <summary>
/// Guarda o usuario autenticado durante a sessao do app. Preenchido pelo LoginViewModel
/// apos autenticar, lido pelo cabecalho (e por qualquer outra tela que precise saber
/// quem esta logado). Limpo no Logoff.
/// </summary>
public class SessaoService
{
	public Usuario? UsuarioLogado { get; set; }
}
