
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebGuarida;
using WebGuarida.Models;

[Authorize(Roles = "Admin")]
public class EmpleadosController : Controller
{
    private readonly GuaridaContext _context;

    public EmpleadosController(GuaridaContext context)
    {
        _context = context;
    }

    // GET: EMPLEADOS
    public async Task<IActionResult> Index()
    {
        return View(await _context.Empleado
            .Where(x => x.Estado == (int)Estado.Activo)
            .OrderBy(x => x.PrimerApellido)
            .ThenBy(x => x.Nombres)
            .ToListAsync());
    }

    // GET: EMPLEADOS/Details/5
    public async Task<IActionResult> Details(int? id)
    {
        if (id == null) return NotFound();
        var empleado = await _context.Empleado.FirstOrDefaultAsync(m => m.Id == id);
        if (empleado == null) return NotFound();
        return View(empleado);
    }

    // GET: EMPLEADOS/Create
    public IActionResult Create()
    {
        return View();
    }

    // POST: EMPLEADOS/Create
    // To protect from overposting attacks, enable the specific properties you want to bind to.
    // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(Empleado empleado)
    {
        // CI obligatorio
        if (string.IsNullOrWhiteSpace(empleado.CedulaIdentidad))
        {
            ModelState.AddModelError("CedulaIdentidad", "La cédula es obligatoria.");
        }
        else
        {
            var existe = await _context.Empleado
                .AnyAsync(e => e.CedulaIdentidad == empleado.CedulaIdentidad.Trim() && e.Estado == (int)Estado.Activo);
            if (existe)
            {
                ModelState.AddModelError("CedulaIdentidad", $"Ya existe un empleado con la cédula '{empleado.CedulaIdentidad.Trim()}'.");
            }
        }

        // Nombres y Cargo obligatorios
        if (string.IsNullOrWhiteSpace(empleado.Nombres))
            ModelState.AddModelError("Nombres", "Los nombres son obligatorios.");
        if (string.IsNullOrWhiteSpace(empleado.Cargo))
            ModelState.AddModelError("Cargo", "El cargo es obligatorio.");

        if (!ModelState.IsValid) return View(empleado);

        empleado.CedulaIdentidad = empleado.CedulaIdentidad.Trim();
        empleado.Nombres = empleado.Nombres.Trim();
        empleado.PrimerApellido = string.IsNullOrWhiteSpace(empleado.PrimerApellido) ? null : empleado.PrimerApellido.Trim();
        empleado.SegundoApellido = string.IsNullOrWhiteSpace(empleado.SegundoApellido) ? null : empleado.SegundoApellido.Trim();
        empleado.Direccion = empleado.Direccion.Trim();
        empleado.Celular = empleado.Celular.Trim();
        empleado.Cargo = empleado.Cargo.Trim();
        empleado.UsuarioRegistro = User.Identity?.Name ?? "Sistema";
        empleado.FechaRegistro = DateTime.Now;
        empleado.Estado = (int)Estado.Activo;

        _context.Add(empleado);
        await _context.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    // GET: EMPLEADOS/Edit/5
    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null) return NotFound();
        var empleado = await _context.Empleado.FindAsync(id);
        if (empleado == null) return NotFound();
        return View(empleado);
    }

    // POST: EMPLEADOS/Edit/5
    // To protect from overposting attacks, enable the specific properties you want to bind to.
    // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, Empleado empleado)
    {
        if (id != empleado.Id) return NotFound();

        // CI obligatorio (excluyendo el actual)
        if (string.IsNullOrWhiteSpace(empleado.CedulaIdentidad))
        {
            ModelState.AddModelError("CedulaIdentidad", "La cédula es obligatoria.");
        }
        else
        {
            var existe = await _context.Empleado
                .AnyAsync(e => e.CedulaIdentidad == empleado.CedulaIdentidad.Trim()
                            && e.Id != id
                            && e.Estado == (int)Estado.Activo);
            if (existe)
            {
                ModelState.AddModelError("CedulaIdentidad", $"Ya existe otro empleado con la cédula '{empleado.CedulaIdentidad.Trim()}'.");
            }
        }

        if (string.IsNullOrWhiteSpace(empleado.Nombres))
            ModelState.AddModelError("Nombres", "Los nombres son obligatorios.");
        if (string.IsNullOrWhiteSpace(empleado.Cargo))
            ModelState.AddModelError("Cargo", "El cargo es obligatorio.");

        if (!ModelState.IsValid) return View(empleado);

        try
        {
            var empExistente = await _context.Empleado.FindAsync(id);
            if (empExistente == null) return NotFound();

            empExistente.CedulaIdentidad = empleado.CedulaIdentidad.Trim();
            empExistente.Nombres = empleado.Nombres.Trim();
            empExistente.PrimerApellido = string.IsNullOrWhiteSpace(empleado.PrimerApellido) ? null : empleado.PrimerApellido.Trim();
            empExistente.SegundoApellido = string.IsNullOrWhiteSpace(empleado.SegundoApellido) ? null : empleado.SegundoApellido.Trim();
            empExistente.FechaNacimiento = empleado.FechaNacimiento;
            empExistente.Direccion = empleado.Direccion.Trim();
            empExistente.Celular = empleado.Celular.Trim();
            empExistente.Cargo = empleado.Cargo.Trim();
            empExistente.UsuarioRegistro = User.Identity?.Name ?? "Sistema";

            _context.Update(empExistente);
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateConcurrencyException)
        {
            if (!EmpleadoExists(empleado.Id)) return NotFound();
            else throw;
        }
        return RedirectToAction(nameof(Index));
    }

    // GET: EMPLEADOS/Delete/5
    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null) return NotFound();
        var empleado = await _context.Empleado.FirstOrDefaultAsync(m => m.Id == id);
        if (empleado == null) return NotFound();
        return View(empleado);
    }

    // POST: EMPLEADOS/Delete/5
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var empleado = await _context.Empleado.FindAsync(id);
        if (empleado != null)
        {
            empleado.Estado = (int)Estado.Eliminado;
            empleado.UsuarioRegistro = User.Identity?.Name ?? "Sistema";
            _context.Update(empleado);
            await _context.SaveChangesAsync();
        }
        return RedirectToAction(nameof(Index));
    }

    private bool EmpleadoExists(int? id)
    {
        return _context.Empleado.Any(e => e.Id == id);
    }
}
