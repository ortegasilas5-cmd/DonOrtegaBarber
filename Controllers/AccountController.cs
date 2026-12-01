
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SalaoBeleza.Data;
using SalaoBeleza.Models;

namespace SalaoBeleza.Controllers
{
    public class AccountController : Controller
    {
        private readonly UserManager<Usuario> _userManager;
        private readonly SignInManager<Usuario> _signInManager;
        private readonly ApplicationDbContext _context;

        public AccountController(
            UserManager<Usuario> userManager,
            SignInManager<Usuario> signInManager,
            ApplicationDbContext context)
        {
            _userManager = userManager;
            _signInManager = signInManager;
            _context = context;
        }

        // Abrir formulário de cadastro
        [HttpGet]
        public IActionResult Cadastro()
        {
            return View();
        }

        // Cadastrar novo cliente
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Cadastro(CadastroViewModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            if (await _userManager.FindByEmailAsync(model.Email) != null)
            {
                ModelState.AddModelError("Email", "Este e-mail já está cadastrado.");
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

            using var transaction = await _context.Database.BeginTransactionAsync();

            var resultado = await _userManager.CreateAsync(usuario, model.Senha);

            if (!resultado.Succeeded)
            {
                foreach (var erro in resultado.Errors)
                    ModelState.AddModelError(string.Empty, erro.Description);

                return View(model);
            }

            var resultadoFuncao = await _userManager.AddToRoleAsync(usuario, "Cliente");

            if (!resultadoFuncao.Succeeded)
            {
                await transaction.RollbackAsync();

                foreach (var erro in resultadoFuncao.Errors)
                    ModelState.AddModelError(string.Empty, erro.Description);

                return View(model);
            }

            var cliente = new Cliente
            {
                nome = model.Nome,
                telefone = model.Telefone,
                data_nascimento = model.DataNascimento,
                UsuarioId = usuario.Id
            };

            _context.Clientes.Add(cliente);
            await _context.SaveChangesAsync();

            await transaction.CommitAsync();

            await _signInManager.SignInAsync(usuario, isPersistent: false);

            return RedirectToAction("Index", "Home");
        }

        // Abrir formulário de login
        [HttpGet]
        public IActionResult Login(string? returnUrl = null)
        {
            ViewData["ReturnUrl"] = returnUrl;
            return View();
        }

        // Realizar login
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(
            string email,
            string senha,
            string? returnUrl = null)
        {
            if (string.IsNullOrWhiteSpace(email) ||
                string.IsNullOrWhiteSpace(senha))
            {
                ModelState.AddModelError(string.Empty, "Informe o e-mail e a senha.");
                return View();
            }

            var usuario = await _userManager.FindByEmailAsync(email);

            if (usuario == null || usuario.Status != "Ativo")
            {
                ModelState.AddModelError(string.Empty, "E-mail ou senha inválidos.");
                return View();
            }

            var resultado = await _signInManager.PasswordSignInAsync(
                usuario.UserName!,
                senha,
                isPersistent: false,
                lockoutOnFailure: true
            );

            if (resultado.Succeeded)
            {
                if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
                    return Redirect(returnUrl);

                return RedirectToAction("Index", "Home");
            }

            ModelState.AddModelError(string.Empty, "E-mail ou senha inválidos.");
            return View();
        }

        // Encerrar sessão
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            await _signInManager.SignOutAsync();

            return RedirectToAction("Index", "Home");
        }
    }
}
