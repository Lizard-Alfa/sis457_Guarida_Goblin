
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebGuarida;
using WebGuarida.Models;

[Authorize]
public class ProveedoresController : Controller
{
    private readonly GuaridaContext _context;

    public ProveedoresController(GuaridaContext context)
    {
        _context = context;
    }

    // GET: PROVEEDORS
    public async Task<IActionResult> Index()
    {
        return View(await _context.Proveedor
            .Where(x => x.Estado == (int)Estado.Activo)
            .OrderBy(x => x.RazonSocial)
            .ToListAsync());
    }

    // GET: PROVEEDORS/Details/5
    public async Task<IActionResult> Details(int? id)
    {
        if (id == null) return NotFound();
        var proveedor = await _context.Proveedor.FirstOrDefaultAsync(m => m.Id == id);
        if (proveedor == null) return NotFound();
        return View(proveedor);
    }

    // GET: PROVEEDORS/Create
    public IActionResult Create()
    {
        return View();
    }

    // POST: PROVEEDORS/Create
    // To protect from overposting attacks, enable the specific properties you want to bind to.
    // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(Proveedor proveedor)
    {
        // Razón social obligatoria
        if (string.IsNullOrWhiteSpace(proveedor.RazonSocial))
        {
            ModelState.AddModelError("RazonSocial", "La razón social es obligatoria.");
        }

        // NIT obligatorio para ambos tipos
        if (string.IsNullOrWhiteSpace(proveedor.Nit))
        {
            ModelState.AddModelError("Nit", "El NIT es obligatorio.");
        }
        else
        {
            // NIT único
            var existeNit = await _context.Proveedor
                .AnyAsync(p => p.Nit == proveedor.Nit.Trim() && p.Estado == (int)Estado.Activo);
            if (existeNit)
            {
                ModelState.AddModelError("Nit", $"Ya existe un proveedor con el NIT '{proveedor.Nit.Trim()}'.");
            }
        }

        // Nacioncal/Internac
        if (string.IsNullOrWhiteSpace(proveedor.Tipo))
        {
            ModelState.AddModelError("Tipo", "El tipo de proveedor es obligatorio.");
        }
        else
        {
            if (proveedor.Tipo.Equals("Nacional", StringComparison.OrdinalIgnoreCase))
            {
                // Nacional
                if (string.IsNullOrWhiteSpace(proveedor.Ciudad))
                    ModelState.AddModelError("Ciudad", "La ciudad es obligatoria para proveedores nacionales.");
                if (string.IsNullOrWhiteSpace(proveedor.Direccion))
                    ModelState.AddModelError("Direccion", "La dirección es obligatoria para proveedores nacionales.");

                proveedor.Pais = "Bolivia";
            }
            else if (proveedor.Tipo.Equals("Internacional", StringComparison.OrdinalIgnoreCase))
            {
                // Internacional
                if (string.IsNullOrWhiteSpace(proveedor.Pais))
                    ModelState.AddModelError("Pais", "El país es obligatorio para proveedores internacionales.");
                else if (proveedor.Pais.Trim().Equals("Bolivia", StringComparison.OrdinalIgnoreCase))
                    ModelState.AddModelError("Pais", "Si es de Bolivia, seleccione tipo 'Nacional'.");

                if (string.IsNullOrWhiteSpace(proveedor.Ciudad))
                    ModelState.AddModelError("Ciudad", "La ciudad es obligatoria.");
                if (string.IsNullOrWhiteSpace(proveedor.Direccion))
                    ModelState.AddModelError("Direccion", "La dirección es obligatoria.");
            }
        }

        if (!ModelState.IsValid)
        {
            return View(proveedor);
        }

        // Normalización de datos
        proveedor.RazonSocial = proveedor.RazonSocial.Trim();
        proveedor.Nit = proveedor.Nit.Trim();
        proveedor.Contacto = string.IsNullOrWhiteSpace(proveedor.Contacto) ? null : proveedor.Contacto.Trim();
        proveedor.Email = string.IsNullOrWhiteSpace(proveedor.Email) ? null : proveedor.Email.Trim();
        proveedor.Telefono = string.IsNullOrWhiteSpace(proveedor.Telefono) ? null : proveedor.Telefono.Trim();
        proveedor.Pais = proveedor.Pais?.Trim();
        proveedor.Ciudad = proveedor.Ciudad?.Trim();
        proveedor.Direccion = proveedor.Direccion?.Trim();
        proveedor.Tipo = proveedor.Tipo.Trim();

        proveedor.UsuarioRegistro = User.Identity?.Name ?? "Sistema";
        proveedor.FechaRegistro = DateTime.Now;
        proveedor.Estado = (int)Estado.Activo;

        _context.Add(proveedor);
        await _context.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    // GET: PROVEEDORS/Edit/5
    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null) return NotFound();
        var proveedor = await _context.Proveedor.FindAsync(id);
        if (proveedor == null) return NotFound();
        return View(proveedor);
    }

    // POST: PROVEEDORS/Edit/5
    // To protect from overposting attacks, enable the specific properties you want to bind to.
    // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, Proveedor proveedor)
    {
        if (id != proveedor.Id) return NotFound();

        // Razón social obligatoria
        if (string.IsNullOrWhiteSpace(proveedor.RazonSocial))
        {
            ModelState.AddModelError("RazonSocial", "La razón social es obligatoria.");
        }

        // NIT obligatorio
        if (string.IsNullOrWhiteSpace(proveedor.Nit))
        {
            ModelState.AddModelError("Nit", "El NIT es obligatorio.");
        }
        else
        {
            var existeNit = await _context.Proveedor
                .AnyAsync(p => p.Nit == proveedor.Nit.Trim()
                            && p.Id != id
                            && p.Estado == (int)Estado.Activo);
            if (existeNit)
            {
                ModelState.AddModelError("Nit", $"Ya existe otro proveedor con el NIT '{proveedor.Nit.Trim()}'.");
            }
        }

        // Nacioncal/Internac
        if (string.IsNullOrWhiteSpace(proveedor.Tipo))
        {
            ModelState.AddModelError("Tipo", "El tipo de proveedor es obligatorio.");
        }
        else
        {
            if (proveedor.Tipo.Equals("Nacional", StringComparison.OrdinalIgnoreCase))
            {
                if (string.IsNullOrWhiteSpace(proveedor.Ciudad))
                    ModelState.AddModelError("Ciudad", "La ciudad es obligatoria para proveedores nacionales.");
                if (string.IsNullOrWhiteSpace(proveedor.Direccion))
                    ModelState.AddModelError("Direccion", "La dirección es obligatoria para proveedores nacionales.");

                proveedor.Pais = "Bolivia";
            }
            else if (proveedor.Tipo.Equals("Internacional", StringComparison.OrdinalIgnoreCase))
            {
                if (string.IsNullOrWhiteSpace(proveedor.Pais))
                    ModelState.AddModelError("Pais", "El país es obligatorio para proveedores internacionales.");
                else if (proveedor.Pais.Trim().Equals("Bolivia", StringComparison.OrdinalIgnoreCase))
                    ModelState.AddModelError("Pais", "Si es de Bolivia, seleccione tipo 'Nacional'.");

                if (string.IsNullOrWhiteSpace(proveedor.Ciudad))
                    ModelState.AddModelError("Ciudad", "La ciudad es obligatoria.");
                if (string.IsNullOrWhiteSpace(proveedor.Direccion))
                    ModelState.AddModelError("Direccion", "La dirección es obligatoria.");
            }
        }

        if (!ModelState.IsValid)
        {
            return View(proveedor);
        }

        try
        {
            var proveedorExistente = await _context.Proveedor.FindAsync(id);
            if (proveedorExistente == null) return NotFound();

            proveedorExistente.Tipo = proveedor.Tipo.Trim();
            proveedorExistente.RazonSocial = proveedor.RazonSocial.Trim();
            proveedorExistente.Nit = proveedor.Nit.Trim();
            proveedorExistente.Contacto = string.IsNullOrWhiteSpace(proveedor.Contacto) ? null : proveedor.Contacto.Trim();
            proveedorExistente.Email = string.IsNullOrWhiteSpace(proveedor.Email) ? null : proveedor.Email.Trim();
            proveedorExistente.Telefono = string.IsNullOrWhiteSpace(proveedor.Telefono) ? null : proveedor.Telefono.Trim();
            proveedorExistente.Pais = proveedor.Pais?.Trim();
            proveedorExistente.Ciudad = proveedor.Ciudad?.Trim();
            proveedorExistente.Direccion = proveedor.Direccion?.Trim();
            proveedorExistente.UsuarioRegistro = User.Identity?.Name ?? "Sistema";

            _context.Update(proveedorExistente);
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateConcurrencyException)
        {
            if (!ProveedorExists(proveedor.Id)) return NotFound();
            else throw;
        }
        return RedirectToAction(nameof(Index));
    }

    // GET: PROVEEDORS/Delete/5
    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null) return NotFound();
        var proveedor = await _context.Proveedor.FirstOrDefaultAsync(m => m.Id == id);
        if (proveedor == null) return NotFound();
        return View(proveedor);
    }

    // POST: PROVEEDORS/Delete/5
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var proveedor = await _context.Proveedor.FindAsync(id);
        if (proveedor != null)
        {
            proveedor.Estado = (int)Estado.Eliminado;
            proveedor.UsuarioRegistro = User.Identity?.Name ?? "Sistema";
            _context.Update(proveedor);
            await _context.SaveChangesAsync();
        }
        return RedirectToAction(nameof(Index));
    }

    // GET: PROVEEDORES/DetallesEliminar/5
    public async Task<IActionResult> DetallesEliminar(int? id)
    {
        if (id == null) return NotFound();
        var proveedor = await _context.Proveedor.FirstOrDefaultAsync(m => m.Id == id);
        if (proveedor == null) return NotFound();
        return PartialView("_DetallesEliminar", proveedor);
    }
    private bool ProveedorExists(int? id)
    {
        return _context.Proveedor.Any(e => e.Id == id);
    }
}
