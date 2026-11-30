using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebGuarida.Models;
namespace WebGuarida.Controllers;

[Authorize(Roles = "Admin")]
public class CompraDetallesController : Controller
{
    private readonly GuaridaContext _context;

    public CompraDetallesController(GuaridaContext context)
    {
        _context = context;
    }

    // GET: COMPRADETALLES?id=5
    public async Task<IActionResult> Index(int? id)
    {
        if (id == null) return NotFound();

        var compra = await _context.Compra
            .Include(c => c.IdProveedorNavigation)
            .Include(c => c.CompraDetalle)
                .ThenInclude(d => d.IdProductoNavigation)
            .FirstOrDefaultAsync(c => c.Id == id);

        if (compra == null) return NotFound();
        return View(compra);
    }
}
