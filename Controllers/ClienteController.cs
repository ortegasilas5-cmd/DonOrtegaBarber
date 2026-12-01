
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SalaoBeleza.Data;
using SalaoBeleza.Models;
using System.Security.Claims;

namespace SalaoBeleza.Controllers
{
    public class ClienteController : Controller
    {
        private readonly ApplicationDbContext _context;

        public ClienteController(ApplicationDbContext context)
        {
            _context = context;
        }

        // Verificar se o cliente pertence ao usuário logado
        private bool EhDonoDoCadastro(Cliente cliente)
        {
            if (User.IsInRole("Administrador"))
                return true;

            var usuarioIdTexto =
                User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

            return int.TryParse(usuarioIdTexto, out int usuarioId)
                && cliente.UsuarioId == usuarioId;
        }

        // Listar clientes
        [Authorize(Roles = "Administrador,Gerente")]
        public async Task<IActionResult> Index()
        {
            var clientes = await _context.Clientes.ToListAsync();

            return View(clientes);
        }

        // Abrir formulário de cadastro
        [Authorize(Roles = "Administrador,Gerente")]
        public IActionResult Create()
        {
            return View();
        }

        // Salvar novo cliente
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Administrador,Gerente")]
        public async Task<IActionResult> Create(Cliente cliente)
        {
            if (ModelState.IsValid)
            {
                // Impedir vínculo indevido com outra conta
                cliente.id_cliente = 0;
                cliente.UsuarioId = null;

                _context.Clientes.Add(cliente);
                await _context.SaveChangesAsync();

                return RedirectToAction(nameof(Index));
            }

            return View(cliente);
        }

        // Abrir formulário de edição
        [Authorize(Roles = "Administrador,Cliente")]
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var cliente = await _context.Clientes.FindAsync(id);

            if (cliente == null)
            {
                return NotFound();
            }

            if (!EhDonoDoCadastro(cliente))
            {
                return Forbid();
            }

            return View(cliente);
        }

        // Salvar alterações
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Administrador,Cliente")]
        public async Task<IActionResult> Edit(int id, Cliente cliente)
        {
            if (id != cliente.id_cliente)
            {
                return NotFound();
            }

            var clienteBanco = await _context.Clientes.FindAsync(id);

            if (clienteBanco == null)
            {
                return NotFound();
            }

            if (!EhDonoDoCadastro(clienteBanco))
            {
                return Forbid();
            }

            if (ModelState.IsValid)
            {
                clienteBanco.nome = cliente.nome;
                clienteBanco.telefone = cliente.telefone;
                clienteBanco.data_nascimento = cliente.data_nascimento;

                await _context.SaveChangesAsync();

                if (User.IsInRole("Cliente"))
                {
                    return RedirectToAction(nameof(Details),
                        new { id = clienteBanco.id_cliente });
                }

                return RedirectToAction(nameof(Index));
            }

            return View(cliente);
        }

        // Visualizar detalhes do cliente
        [Authorize(Roles = "Administrador,Gerente,Cliente")]
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var cliente = await _context.Clientes
                .FirstOrDefaultAsync(c => c.id_cliente == id);

            if (cliente == null)
            {
                return NotFound();
            }

            if (!EhDonoDoCadastro(cliente) &&
                !User.IsInRole("Gerente"))
            {
                return Forbid();
            }

            return View(cliente);
        }

        // Confirmar exclusão
        [Authorize(Roles = "Administrador")]
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var cliente = await _context.Clientes
                .FirstOrDefaultAsync(c => c.id_cliente == id);

            if (cliente == null)
            {
                return NotFound();
            }

            return View(cliente);
        }

        // Excluir cliente
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Administrador")]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var cliente = await _context.Clientes.FindAsync(id);

            if (cliente != null)
            {
                _context.Clientes.Remove(cliente);
                await _context.SaveChangesAsync();
            }

            return RedirectToAction(nameof(Index));
        }
    }
}
