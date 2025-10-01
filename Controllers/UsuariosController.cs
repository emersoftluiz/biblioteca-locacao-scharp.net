using BibliotecaLocacao.Data;
using BibliotecaLocacao.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BibliotecaLocacao.Controllers
{
    [Authorize(Roles = "Admin")]
    public class UsuariosController : Controller
    {
        private readonly UserManager<Usuario> _userManager;
        private readonly BibliotecaDbContext _context;

        public UsuariosController(UserManager<Usuario> userManager, BibliotecaDbContext context)
        {
            _userManager = userManager;
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            var usuarios = await _userManager.Users.ToListAsync();
            return View(usuarios);
        }

        public async Task<IActionResult> Edit(string id)
        {
            var usuario = await _userManager.FindByIdAsync(id);
            if (usuario == null) return NotFound();
            return View(usuario);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(string id, Usuario model)
        {
            var usuario = await _userManager.FindByIdAsync(id);
            if (usuario == null) return NotFound();

            usuario.Nome = model.Nome;
            usuario.Telefone = model.Telefone;
            usuario.TipoPerfil = model.TipoPerfil;

            var result = await _userManager.UpdateAsync(usuario);
            if (result.Succeeded)
                return RedirectToAction(nameof(Index));

            ModelState.AddModelError("", "Erro ao atualizar usuário.");
            return View(model);
        }

        public async Task<IActionResult> Delete(string id)
        {
            var usuario = await _userManager.FindByIdAsync(id);
            if (usuario == null) return NotFound();
            return View(usuario);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(string id)
        {
            var usuario = await _userManager.FindByIdAsync(id);
            if (usuario == null) return NotFound();

            // Verifica se o usuário possui locações pendentes
            bool possuiLocacoesPendentes = await _context.Locacoes
                .AnyAsync(l => l.UsuarioId == usuario.Id && l.Status == "Pendente");

            if (possuiLocacoesPendentes)
            {
                TempData["ErroExclusao"] = "Este usuário não pode ser excluído pois possui locações pendentes.";
                return RedirectToAction("Delete", new { id });
            }

            await _userManager.DeleteAsync(usuario);
            return RedirectToAction(nameof(Index));
        }

        public IActionResult Create() => View();

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Usuario model, string senha)
        {
            if (ModelState.IsValid)
            {
                model.UserName = model.Email;

                var result = await _userManager.CreateAsync(model, senha);
                if (result.Succeeded)
                {
                    await _userManager.AddToRoleAsync(model, model.TipoPerfil);
                    return RedirectToAction(nameof(Index));
                }
                foreach (var error in result.Errors)
                {
                    ModelState.AddModelError("", error.Description);
                }
            }
            return View(model);
        }
    }
}