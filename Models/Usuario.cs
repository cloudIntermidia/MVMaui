using SQLite;

namespace MVMaui.Models;

/// <summary>
/// Usuario autenticado localmente. Estrutura minima so para a tela de Login funcionar
/// (login/senha ja sincronizados previamente do servidor). Campos adicionais entram
/// conforme as proximas telas precisarem (ex: permissoes, vendedor/representante vinculado).
/// </summary>
[Table("Usuario")]
public class Usuario
{
	[PrimaryKey, AutoIncrement]
	public int Id { get; set; }

	public string Login { get; set; } = string.Empty;

	public string Senha { get; set; } = string.Empty;

	public string Nome { get; set; } = string.Empty;

	/// <summary>
	/// Codigo do usuario no servidor - usado como "userID" nas chamadas de sincronizacao.
	/// Comeca em 0 porque hoje o usuario de teste e local (nunca veio de uma sincronizacao
	/// real); passa a vir preenchido quando a tabela de Usuario for baixada do servidor
	/// pelo motor de Sincronizacao.
	/// </summary>
	public int CodUsuario { get; set; }
}
