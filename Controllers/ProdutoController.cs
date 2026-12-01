
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SalaoBeleza.Data;
using SalaoBeleza.Models;

namespace SalaoBeleza.Controllers
{
    [Authorize(Roles = "Administrador,Gerente")]
    public class ProdutoController : Controller
    {
        private readonly ApplicationDbContext _context;

        public ProdutoController(ApplicationDbContext context)
        {
            _context = context;
        }

        // Listar produtos - acesso para Administrador e Gerente
        public async Task<IActionResult> Index()
        {
            var produtos = await _context.Produtos.ToListAsync();

            return View(produtos);
        }

        // Abrir formulário de cadastro
        [Authorize(Roles = "Administrador")]
        public IActionResult Create()
        {
            return View();
        }

        // Salvar novo produto
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Administrador")]
        public async Task<IActionResult> Create(Produto produto)
        {
            if (ModelState.IsValid)
            {
                _context.Produtos.Add(produto);
                await _context.SaveChangesAsync();

                return RedirectToAction(nameof(Index));
            }

            return View(produto);
        }

        // Abrir formulário de edição
        [Authorize(Roles = "Administrador")]
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var produto = await _context.Produtos.FindAsync(id);

            if (produto == null)
            {
                return NotFound();
            }

            return View(produto);
        }

        // Salvar alterações
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Administrador")]
        public async Task<IActionResult> Edit(int id, Produto produto)
        {
            if (id != produto.id_produto)
            {
                return NotFound();
            }

            if (ModelState.IsValid)
            {
                var produtoBanco = await _context.Produtos.FindAsync(id);

                if (produtoBanco == null)
                {
                    return NotFound();
                }

                produtoBanco.nome = produto.nome;
                produtoBanco.marca = produto.marca;
                produtoBanco.preco = produto.preco;
                produtoBanco.estoque = produto.estoque;

                await _context.SaveChangesAsync();

                return RedirectToAction(nameof(Index));
            }

            return View(produto);
        }

        // Confirmar exclusão
        [Authorize(Roles = "Administrador")]
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var produto = await _context.Produtos
                .FirstOrDefaultAsync(p => p.id_produto == id);

            if (produto == null)
            {
                return NotFound();
            }

            return View(produto);
        }

        // Excluir produto
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Administrador")]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var produto = await _context.Produtos.FindAsync(id);

            if (produto != null)
            {
                _context.Produtos.Remove(produto);
                await _context.SaveChangesAsync();
            }

            return RedirectToAction(nameof(Index));
        }
    }
}
