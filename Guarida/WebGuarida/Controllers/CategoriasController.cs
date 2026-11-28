using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebGuarida.Models;

namespace WebGuarida.Controllers
{
    [Authorize]
    public class CategoriasController : Controller
    {
        private readonly GuaridaContext _context;

        public CategoriasController(GuaridaContext context)
        {
            _context = context;
        }

        // GET: CATEGORIAS
        public async Task<IActionResult> Index()
        {
            // Incluye el conteo de productos activos por categoría
            var categorias = await _context.Categoria
                .Where(x => x.Estado == (int)Estado.Activo)
                .OrderBy(x => x.Nombre)
                .Select(c => new
                {
                    c.Id,
                    c.Nombre,
                    c.Descripcion,
                    c.UsuarioRegistro,
                    c.FechaRegistro,
                    c.Estado,
                    TotalProductos = _context.Producto.Count(p => p.IdCategoria == c.Id && p.Estado == (int)Estado.Activo)
                })
                .ToListAsync();

            // Usamos ViewBag para pasar la lista anónima
            ViewBag.Categorias = categorias;
            return View();
        }

        // GET: CATEGORIAS/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null) return NotFound();

            var categoria = await _context.Categoria
                .Include(c => c.Producto) // navegación inversa
                .FirstOrDefaultAsync(m => m.Id == id);

            if (categoria == null) return NotFound();
            return View(categoria);
        }

        // GET: CATEGORIAS/Create
        public IActionResult Create()
        {
            return View();
        }

        // POST: CATEGORIAS/Create
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Categoria categoria)
        {
            // Validación: nombre obligatorio
            if (string.IsNullOrWhiteSpace(categoria.Nombre))
            {
                ModelState.AddModelError("Nombre", "El nombre de la categoría es obligatorio.");
                return View(categoria);
            }

            // Validación: no debe existir otra categoría con el mismo nombre
            var existe = await _context.Categoria
                .AnyAsync(c => c.Nombre.ToLower() == categoria.Nombre.ToLower().Trim()
                            && c.Estado == (int)Estado.Activo);
            if (existe)
            {
                ModelState.AddModelError("Nombre", $"Ya existe una categoría con el nombre '{categoria.Nombre.Trim()}'.");
                return View(categoria);
            }
            categoria.Nombre = categoria.Nombre.Trim();
            categoria.Descripcion = string.IsNullOrWhiteSpace(categoria.Descripcion)
                ? null
                : categoria.Descripcion.Trim();
            categoria.UsuarioRegistro = User.Identity?.Name ?? "Sistema";
            categoria.FechaRegistro = DateTime.Now;
            categoria.Estado = (int)Estado.Activo;

            _context.Add(categoria);
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        // GET(editar): CATEGORIAS/Edit/5
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null) return NotFound();

            var categoria = await _context.Categoria.FindAsync(id);
            if (categoria == null) return NotFound();

            return View(categoria);
        }

        // POST: CATEGORIAS/Edit/5
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, Categoria categoria)
        {
            if (id != categoria.Id) return NotFound();

            // Validación: nombre obligatorio
            if (string.IsNullOrWhiteSpace(categoria.Nombre))
            {
                ModelState.AddModelError("Nombre", "El nombre de la categoría es obligatorio.");
                return View(categoria);
            }

            // Validación: no debe existir otra categoría con el mismo nombre
            var existe = await _context.Categoria
                .AnyAsync(c => c.Nombre.ToLower() == categoria.Nombre.ToLower().Trim()
                            && c.Id != id
                            && c.Estado == (int)Estado.Activo);
            if (existe)
            {
                ModelState.AddModelError("Nombre", $"Ya existe otra categoría con el nombre '{categoria.Nombre.Trim()}'.");
                return View(categoria);
            }

            try
            {
                var categoriaExistente = await _context.Categoria.FindAsync(id);
                if (categoriaExistente == null) return NotFound();

                categoriaExistente.Nombre = categoria.Nombre.Trim();
                categoriaExistente.Descripcion = string.IsNullOrWhiteSpace(categoria.Descripcion)
                    ? null
                    : categoria.Descripcion.Trim();
                categoriaExistente.UsuarioRegistro = User.Identity?.Name ?? "Sistema";

                _context.Update(categoriaExistente);
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!CategoriaExists(categoria.Id)) return NotFound();
                else throw;
            }
            return RedirectToAction(nameof(Index));
        }

        // GET: CATEGORIAS/Delete/5
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null) return NotFound();

            var categoria = await _context.Categoria
                .Include(c => c.Producto)
                .FirstOrDefaultAsync(m => m.Id == id);

            if (categoria == null) return NotFound();

            // Advertencia si tiene productos asociados
            var productosAsociados = categoria.Producto.Count(p => p.Estado == (int)Estado.Activo);
            if (productosAsociados > 0)
            {
                ViewBag.Advertencia = $"Esta categoría tiene { productosAsociados } producto(s) activo(s). Al eliminarla, los productos quedarán sin categoría visible.";
            }

            return View(categoria);
        }

        // POST: CATEGORIAS/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var categoria = await _context.Categoria.FindAsync(id);
            if (categoria != null)
            {
                // Eliminación lógica
                categoria.Estado = (int)Estado.Eliminado;
                categoria.UsuarioRegistro = User.Identity?.Name ?? "Sistema";
                _context.Update(categoria);

                await _context.SaveChangesAsync();
            }
            return RedirectToAction(nameof(Index));
        }

        private bool CategoriaExists(int id)
        {
            return _context.Categoria.Any(e => e.Id == id && e.Estado == (int)Estado.Activo);
        }
    }
}
