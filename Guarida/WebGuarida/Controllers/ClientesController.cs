using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebGuarida;
using WebGuarida.Models;

    [Authorize]
public class ClientesController : Controller
{
    private readonly GuaridaContext _context;

    public ClientesController(GuaridaContext context)
    {
        _context = context;
    }

    // GET: CLIENTES
    public async Task<IActionResult> Index()
    {
        return View(await _context.Cliente
            .Where(x => x.Estado == (int)Estado.Activo)
            .OrderBy(x => x.Apellidos)
            .ThenBy(x => x.Nombres)
            .ToListAsync());
    }

    // GET: CLIENTES/Details/5
    public async Task<IActionResult> Details(int? id)
    {
        if (id == null) return NotFound();
        var cliente = await _context.Cliente.FirstOrDefaultAsync(m => m.Id == id);
        if (cliente == null) return NotFound();
        return View(cliente);
    }

    // GET: CLIENTES/Create
    public IActionResult Create()
    {
        return View();
    }

    // POST: CLIENTES/Create
    // To protect from overposting attacks, enable the specific properties you want to bind to.
    // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(Cliente cliente)
    {
        if (string.IsNullOrWhiteSpace(cliente.CedulaIdentidad))
        {
            ModelState.AddModelError("CedulaIdentidad", "La cédula es obligatoria.");
            return View(cliente);
        }

        if (string.IsNullOrWhiteSpace(cliente.Nombres) || string.IsNullOrWhiteSpace(cliente.Apellidos))
        {
            ModelState.AddModelError("Nombres", "Nombres y apellidos son obligatorios.");
            return View(cliente);
        }

        var existe = await _context.Cliente
            .AnyAsync(c => c.CedulaIdentidad == cliente.CedulaIdentidad.Trim()
                        && c.Estado == (int)Estado.Activo);
        if (existe)
        {
            ModelState.AddModelError("CedulaIdentidad", $"Ya existe un cliente con la cédula '{cliente.CedulaIdentidad.Trim()}'.");
            return View(cliente);
        }

        cliente.CedulaIdentidad = cliente.CedulaIdentidad.Trim();
        cliente.Nombres = cliente.Nombres.Trim();
        cliente.Apellidos = cliente.Apellidos.Trim();
        cliente.Ciudad = string.IsNullOrWhiteSpace(cliente.Ciudad) ? null : cliente.Ciudad.Trim();
        cliente.UsuarioRegistro = User.Identity?.Name ?? "Sistema";
        cliente.FechaRegistro = DateTime.Now;
        cliente.Estado = (int)Estado.Activo;

        _context.Add(cliente);
        await _context.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    // GET: CLIENTES/Edit/5
    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var cliente = await _context.Cliente.FindAsync(id);
        if (cliente == null)
        {
            return NotFound();
        }
        return View(cliente);
    }

    // POST: CLIENTES/Edit/5
    // To protect from overposting attacks, enable the specific properties you want to bind to.
    // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, Cliente cliente)
    {
        if (id != cliente.Id) return NotFound();

        if (string.IsNullOrWhiteSpace(cliente.CedulaIdentidad))
        {
            ModelState.AddModelError("CedulaIdentidad", "La cédula es obligatoria.");
            return View(cliente);
        }

        var existe = await _context.Cliente
            .AnyAsync(c => c.CedulaIdentidad == cliente.CedulaIdentidad.Trim()
                        && c.Id != id
                        && c.Estado == (int)Estado.Activo);
        if (existe)
        {
            ModelState.AddModelError("CedulaIdentidad", $"Ya existe otro cliente con la cédula '{cliente.CedulaIdentidad.Trim()}'.");
            return View(cliente);
        }

        try
        {
            var clienteExistente = await _context.Cliente.FindAsync(id);
            if (clienteExistente == null) return NotFound();

            clienteExistente.CedulaIdentidad = cliente.CedulaIdentidad.Trim();
            clienteExistente.Nombres = cliente.Nombres.Trim();
            clienteExistente.Apellidos = cliente.Apellidos.Trim();
            clienteExistente.Ciudad = string.IsNullOrWhiteSpace(cliente.Ciudad) ? null : cliente.Ciudad.Trim();
            clienteExistente.UsuarioRegistro = User.Identity?.Name ?? "Sistema";

            _context.Update(clienteExistente);
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateConcurrencyException)
        {
            if (!ClienteExists(cliente.Id)) return NotFound();
            else throw;
        }
        return RedirectToAction(nameof(Index));
    }

    // GET: CLIENTES/Delete/5
    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null) return NotFound();
        var cliente = await _context.Cliente.FirstOrDefaultAsync(m => m.Id == id);
        if (cliente == null) return NotFound();
        return View(cliente);
    }

    // POST: CLIENTES/Delete/5
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var cliente = await _context.Cliente.FindAsync(id);
        if (cliente != null)
        {
            cliente.Estado = (int)Estado.Eliminado;
            cliente.UsuarioRegistro = User.Identity?.Name ?? "Sistema";
            _context.Update(cliente);
            await _context.SaveChangesAsync();
        }
        return RedirectToAction(nameof(Index));
    }

    // GET: CLIENTES/DetallesEliminar/5
    public async Task<IActionResult> DetallesEliminar(int? id)
    {
        if (id == null) return NotFound();
        var cliente = await _context.Cliente.FirstOrDefaultAsync(m => m.Id == id);
        if (cliente == null) return NotFound();
        return PartialView("_DetallesEliminar", cliente);
    }
    private bool ClienteExists(int? id)
    {
        return _context.Cliente.Any(e => e.Id == id);
    }
}
