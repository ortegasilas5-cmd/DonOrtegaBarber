
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using SalaoBeleza.Data;
using SalaoBeleza.Models;

namespace SalaoBeleza.Controllers
{
    [Authorize]
    public class AgendamentoController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<Usuario> _userManager;

        public AgendamentoController(
            ApplicationDbContext context,
            UserManager<Usuario> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // Verificar se o usuário é administrativo
        private bool UsuarioAdministrativo()
        {
            return User.IsInRole("Administrador") ||
                   User.IsInRole("Gerente");
        }

        // Listar agendamentos
        public async Task<IActionResult> Index()
        {
            var consulta = _context.Agendamentos
                .Include(a => a.Cliente)
                .Include(a => a.Profissional)
                .Include(a => a.Servico)
                .AsQueryable();

            // Cliente visualiza somente seus agendamentos
            if (!UsuarioAdministrativo())
            {
                var usuario = await _userManager.GetUserAsync(User);

                if (usuario == null)
                    return Forbid();

                var cliente = await _context.Clientes
                    .FirstOrDefaultAsync(c => c.UsuarioId == usuario.Id);

                if (cliente == null)
                    return Forbid();

                consulta = consulta.Where(
                    a => a.id_cliente == cliente.id_cliente
                );
            }

            var agendamentos = await consulta
                .OrderBy(a => a.data_hora)
                .ToListAsync();

            return View(agendamentos);
        }

        // Abrir formulário
        public async Task<IActionResult> Create()
        {
            await CarregarListas();
            return View();
        }

        // Salvar novo agendamento
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Agendamento agendamento)
        {
            if (!UsuarioAdministrativo())
            {
                // Identificar o cliente pela conta autenticada
                var usuario = await _userManager.GetUserAsync(User);

                if (usuario == null)
                    return Forbid();

                var cliente = await _context.Clientes
                    .FirstOrDefaultAsync(c => c.UsuarioId == usuario.Id);

                if (cliente == null)
                {
                    ModelState.AddModelError(
                        string.Empty,
                        "Sua conta não possui um cadastro de cliente vinculado."
                    );

                    await CarregarListas(agendamento);
                    return View(agendamento);
                }

                // Não confiar em IDs enviados pelo formulário
                agendamento.id_cliente = cliente.id_cliente;

                // Cliente não escolhe o status
                agendamento.status = "agendado";
            }

            // Validar existência do cliente
            bool clienteExiste = await _context.Clientes
                .AnyAsync(c => c.id_cliente == agendamento.id_cliente);

            if (!clienteExiste)
            {
                ModelState.AddModelError(
                    "id_cliente",
                    "Selecione um cliente válido."
                );
            }

            // Validar existência do profissional
            bool profissionalExiste = await _context.Profissionais
                .AnyAsync(p => p.id_profissional == agendamento.id_profissional);

            if (!profissionalExiste)
            {
                ModelState.AddModelError(
                    "id_profissional",
                    "Selecione um profissional válido."
                );
            }

            // Validar existência do serviço
            bool servicoExiste = await _context.Servicos
                .AnyAsync(s => s.id_servico == agendamento.id_servico);

            if (!servicoExiste)
            {
                ModelState.AddModelError(
                    "id_servico",
                    "Selecione um serviço válido."
                );
            }

            if (ModelState.IsValid)
            {
                var conflito = await VerificarConflito(agendamento);

                if (conflito)
                {
                    ModelState.AddModelError(
                        "data_hora",
                        "Este profissional já possui um agendamento nesse horário."
                    );
                }
                else
                {
                    _context.Agendamentos.Add(agendamento);
                    await _context.SaveChangesAsync();

                    return RedirectToAction(nameof(Index));
                }
            }

            await CarregarListas(agendamento);
            return View(agendamento);
        }

        // Abrir edição: somente Gerente e Administrador
        [Authorize(Roles = "Administrador,Gerente")]
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
                return NotFound();

            var agendamento = await _context.Agendamentos
                .FindAsync(id);

            if (agendamento == null)
                return NotFound();

            await CarregarListas(agendamento);
            return View(agendamento);
        }

        // Salvar alterações
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Administrador,Gerente")]
        public async Task<IActionResult> Edit(
            int id,
            Agendamento agendamento)
        {
            if (id != agendamento.id_agendamento)
                return NotFound();

            bool clienteExiste = await _context.Clientes
                .AnyAsync(c => c.id_cliente == agendamento.id_cliente);

            bool profissionalExiste = await _context.Profissionais
                .AnyAsync(p => p.id_profissional == agendamento.id_profissional);

            bool servicoExiste = await _context.Servicos
                .AnyAsync(s => s.id_servico == agendamento.id_servico);

            if (!clienteExiste)
                ModelState.AddModelError("id_cliente", "Cliente inválido.");

            if (!profissionalExiste)
                ModelState.AddModelError("id_profissional", "Profissional inválido.");

            if (!servicoExiste)
                ModelState.AddModelError("id_servico", "Serviço inválido.");

            if (ModelState.IsValid)
            {
                var conflito = await VerificarConflito(
                    agendamento,
                    id
                );

                if (conflito)
                {
                    ModelState.AddModelError(
                        "data_hora",
                        "Este profissional já possui um agendamento nesse horário."
                    );
                }
                else
                {
                    _context.Entry(agendamento).State =
                        EntityState.Modified;

                    await _context.SaveChangesAsync();

                    return RedirectToAction(nameof(Index));
                }
            }

            await CarregarListas(agendamento);
            return View(agendamento);
        }

        // Visualizar detalhes
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
                return NotFound();

            var agendamento = await _context.Agendamentos
                .Include(a => a.Cliente)
                .Include(a => a.Profissional)
                .Include(a => a.Servico)
                .FirstOrDefaultAsync(
                    a => a.id_agendamento == id
                );

            if (agendamento == null)
                return NotFound();

            if (!UsuarioAdministrativo())
            {
                var usuario = await _userManager.GetUserAsync(User);

                if (usuario == null)
                    return Forbid();

                var pertenceAoCliente = await _context.Clientes
                    .AnyAsync(c =>
                        c.UsuarioId == usuario.Id &&
                        c.id_cliente == agendamento.id_cliente
                    );

                if (!pertenceAoCliente)
                    return Forbid();
            }

            return View(agendamento);
        }

        // Abrir confirmação de exclusão
        [Authorize(Roles = "Administrador,Gerente")]
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
                return NotFound();

            var agendamento = await _context.Agendamentos
                .Include(a => a.Cliente)
                .Include(a => a.Profissional)
                .Include(a => a.Servico)
                .FirstOrDefaultAsync(
                    a => a.id_agendamento == id
                );

            if (agendamento == null)
                return NotFound();

            return View(agendamento);
        }

        // Confirmar exclusão
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Administrador,Gerente")]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var agendamento = await _context.Agendamentos
                .FindAsync(id);

            if (agendamento != null)
            {
                _context.Agendamentos.Remove(agendamento);
                await _context.SaveChangesAsync();
            }

            return RedirectToAction(nameof(Index));
        }

        // Carregar listas dos formulários
        private async Task CarregarListas(
            Agendamento? agendamento = null)
        {
            ViewBag.Clientes = new SelectList(
                await _context.Clientes.ToListAsync(),
                "id_cliente",
                "nome",
                agendamento?.id_cliente
            );

            ViewBag.Profissionais = new SelectList(
                await _context.Profissionais.ToListAsync(),
                "id_profissional",
                "nome",
                agendamento?.id_profissional
            );

            ViewBag.Servicos = new SelectList(
                await _context.Servicos.ToListAsync(),
                "id_servico",
                "nome",
                agendamento?.id_servico
            );
        }

        // Verificar conflito de horários
        private async Task<bool> VerificarConflito(
            Agendamento agendamento,
            int? idIgnorado = null)
        {
            var servico = await _context.Servicos
                .FindAsync(agendamento.id_servico);

            if (servico == null)
                return false;

            var inicio = agendamento.data_hora;
            var fim = inicio.AddMinutes(servico.duracao_min);

            var agendamentos = await _context.Agendamentos
                .Include(a => a.Servico)
                .Where(a =>
                    a.id_profissional == agendamento.id_profissional &&
                    a.status != "cancelado" &&
                    (!idIgnorado.HasValue ||
                     a.id_agendamento != idIgnorado.Value))
                .ToListAsync();

            return agendamentos.Any(a =>
                a.Servico != null &&
                inicio < a.data_hora.AddMinutes(a.Servico.duracao_min) &&
                fim > a.data_hora
            );
        }
    }
}
