
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SalaoBeleza.Data;
using SalaoBeleza.Models;

namespace SalaoBeleza.Controllers
{
    [Authorize(Roles = "Administrador")]
    public class AdminController : Controller
    {
        private readonly UserManager<Usuario> _userManager;
        private readonly RoleManager<IdentityRole<int>> _roleManager;
        private readonly ApplicationDbContext _context;

        public AdminController(
            UserManager<Usuario> userManager,
            RoleManager<IdentityRole<int>> roleManager,
            ApplicationDbContext context)
        {
            _userManager = userManager;
            _roleManager = roleManager;
            _context = context;
        }

        // Listar usuários
        public async Task<IActionResult> Index()
        {
            var usuarios = await _userManager.Users
                .OrderBy(u => u.Nome)
                .ToListAsync();

            var listaUsuarios = new List<AdminUsuarioViewModel>();

            foreach (var usuario in usuarios)
            {
                var funcoes = await _userManager.GetRolesAsync(usuario);

                listaUsuarios.Add(new AdminUsuarioViewModel
                {
                    Id = usuario.Id,
                    Nome = usuario.Nome,
                    Email = usuario.Email ?? string.Empty,
                    Funcao = funcoes.FirstOrDefault() ?? "Sem função",
                    Status = usuario.Status,
                    FuncoesDisponiveis = new List<string>
                    {
                        "Cliente",
                        "Gerente",
                        "Administrador"
                    }
                });
            }

            return View(listaUsuarios);
        }

        // Abrir formulário de criação de usuário
        [HttpGet]
        public IActionResult CriarUsuario()
        {
            return View(new CriarUsuarioAdminViewModel());
        }

        // Criar novo gerente ou administrador
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CriarUsuario(
            CriarUsuarioAdminViewModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            var funcoesPermitidas = new[]
            {
                "Gerente",
                "Administrador"
            };

            if (!funcoesPermitidas.Contains(model.Funcao))
            {
                ModelState.AddModelError(
                    "Funcao",
                    "A função selecionada é inválida.");

                return View(model);
            }

            if (!await _roleManager.RoleExistsAsync(model.Funcao))
            {
                ModelState.AddModelError(
                    "Funcao",
                    "Essa função não está cadastrada.");

                return View(model);
            }

            var emailExistente =
                await _userManager.FindByEmailAsync(model.Email);

            if (emailExistente != null)
            {
                ModelState.AddModelError(
                    "Email",
                    "Este e-mail já está cadastrado.");

                return View(model);
            }

            var usuario = new Usuario
            {
                UserName = model.Email,
                Email = model.Email,
                Nome = model.Nome,
                Status = "Ativo",
                EmailConfirmed = true
            };

            using var transaction =
                await _context.Database.BeginTransactionAsync();

            var resultado = await _userManager.CreateAsync(
                usuario,
                model.Senha);

            if (!resultado.Succeeded)
            {
                await transaction.RollbackAsync();

                foreach (var erro in resultado.Errors)
                {
                    ModelState.AddModelError(
                        string.Empty,
                        erro.Description);
                }

                return View(model);
            }

            var resultadoFuncao = await _userManager.AddToRoleAsync(
                usuario,
                model.Funcao);

            if (!resultadoFuncao.Succeeded)
            {
                await transaction.RollbackAsync();

                foreach (var erro in resultadoFuncao.Errors)
                {
                    ModelState.AddModelError(
                        string.Empty,
                        erro.Description);
                }

                return View(model);
            }

            await transaction.CommitAsync();

            TempData["MensagemSucesso"] =
                "Usuário criado com sucesso!";

            return RedirectToAction(nameof(Index));
        }

        // Alterar função de um usuário
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AlterarFuncao(
            int id,
            string novaFuncao)
        {
            var funcoesPermitidas = new[]
            {
                "Cliente",
                "Gerente",
                "Administrador"
            };

            if (!funcoesPermitidas.Contains(novaFuncao))
            {
                TempData["MensagemErro"] = "Função selecionada inválida.";
                return RedirectToAction(nameof(Index));
            }

            if (!await _roleManager.RoleExistsAsync(novaFuncao))
            {
                TempData["MensagemErro"] = "Essa função não está cadastrada.";
                return RedirectToAction(nameof(Index));
            }

            var usuario = await _userManager.FindByIdAsync(id.ToString());

            if (usuario == null)
            {
                TempData["MensagemErro"] = "Usuário não encontrado.";
                return RedirectToAction(nameof(Index));
            }

            var funcoesAtuais = await _userManager.GetRolesAsync(usuario);

            if (funcoesAtuais.Contains(novaFuncao))
            {
                TempData["MensagemErro"] = "O usuário já possui essa função.";
                return RedirectToAction(nameof(Index));
            }

            // Impedir que o administrador remova sua própria função
            if (usuario.Id.ToString() == _userManager.GetUserId(User))
            {
                TempData["MensagemErro"] =
                    "Você não pode alterar sua própria função administrativa.";
                return RedirectToAction(nameof(Index));
            }

            // Impedir que o último administrador perca sua função
            if (funcoesAtuais.Contains("Administrador") &&
                novaFuncao != "Administrador")
            {
                var administradores =
                    await _userManager.GetUsersInRoleAsync("Administrador");

                if (administradores.Count <= 1)
                {
                    TempData["MensagemErro"] =
                        "Não é possível remover a função do último administrador.";
                    return RedirectToAction(nameof(Index));
                }
            }

            using var transaction =
                await _context.Database.BeginTransactionAsync();

            if (funcoesAtuais.Any())
            {
                var remocao = await _userManager.RemoveFromRolesAsync(
                    usuario,
                    funcoesAtuais);

                if (!remocao.Succeeded)
                {
                    await transaction.RollbackAsync();
                    TempData["MensagemErro"] =
                        "Não foi possível remover a função anterior.";
                    return RedirectToAction(nameof(Index));
                }
            }

            var resultado = await _userManager.AddToRoleAsync(
                usuario,
                novaFuncao);

            if (!resultado.Succeeded)
            {
                await transaction.RollbackAsync();
                TempData["MensagemErro"] =
                    "Não foi possível atribuir a nova função.";
                return RedirectToAction(nameof(Index));
            }

            await transaction.CommitAsync();

            TempData["MensagemSucesso"] =
                "Função do usuário alterada com sucesso!";

            return RedirectToAction(nameof(Index));
        }

        // Ativar ou desativar uma conta
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AlterarStatus(int id)
        {
            var usuario = await _userManager.FindByIdAsync(id.ToString());

            if (usuario == null)
            {
                TempData["MensagemErro"] = "Usuário não encontrado.";
                return RedirectToAction(nameof(Index));
            }

            // Impedir que o administrador desative a própria conta
            if (usuario.Id.ToString() == _userManager.GetUserId(User))
            {
                TempData["MensagemErro"] =
                    "Você não pode alterar o status da sua própria conta.";

                return RedirectToAction(nameof(Index));
            }

            var funcoes = await _userManager.GetRolesAsync(usuario);

            // Impedir a desativação do último administrador ativo
            if (usuario.Status == "Ativo" &&
                funcoes.Contains("Administrador"))
            {
                var administradores =
                    await _userManager.GetUsersInRoleAsync("Administrador");

                var administradoresAtivos = administradores
                    .Count(a => a.Status == "Ativo");

                if (administradoresAtivos <= 1)
                {
                    TempData["MensagemErro"] =
                        "Não é possível desativar o último administrador ativo.";

                    return RedirectToAction(nameof(Index));
                }
            }

            if (usuario.Status == "Ativo")
            {
                usuario.Status = "Inativo";
            }
            else if (usuario.Status == "Inativo")
            {
                usuario.Status = "Ativo";
            }
            else
            {
                TempData["MensagemErro"] =
                    "O status atual da conta é inválido.";

                return RedirectToAction(nameof(Index));
            }

            var resultado = await _userManager.UpdateAsync(usuario);

            if (!resultado.Succeeded)
            {
                TempData["MensagemErro"] =
                    "Não foi possível atualizar o status da conta.";

                return RedirectToAction(nameof(Index));
            }

            TempData["MensagemSucesso"] =
                "Status da conta atualizado com sucesso!";

            return RedirectToAction(nameof(Index));
        }
    }
}
