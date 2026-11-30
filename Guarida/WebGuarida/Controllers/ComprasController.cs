using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebGuarida.Models;
namespace WebGuarida.Controllers;

[Authorize(Roles = "Admin")]
public class ComprasController : Controller
{
    private readonly GuaridaContext _context;

    // Estados de envío de una compra (pedido a un proveedor)
    private const string Pendiente = "Pendiente";
    private const string EnCamino = "En camino";
    private const string EnAduana = "En Aduana";
    private const string Recibido = "Recibido";
    private const string Cancelado = "Cancelado";

    // Estados que se pueden elegir al registrar una compra nueva
    private static readonly string[] EstadosIniciales = { Pendiente, EnCamino, EnAduana, Recibido };

    // Estados de seguimiento (para marcar como Recibido se usa la acción Recibir)
    private static readonly string[] EstadosSeguimiento = { Pendiente, EnCamino, EnAduana };

    public ComprasController(GuaridaContext context)
    {
        _context = context;
    }

    private string ObtenerNombreUsuario()
    {
        return User.Identity?.Name ?? "sistema";
    }

    //  LISTADO

    public async Task<IActionResult> Index()
    {
        var compras = await _context.Compra
            .Include(c => c.IdProveedorNavigation)
            .Where(c => c.Estado == (int)Estado.Activo || c.Estado == (int)Estado.Inactivo)
            .OrderByDescending(c => c.Id)
            .ToListAsync();

        ViewBag.EstadosSeguimiento = EstadosSeguimiento;
        return View(compras);
    }

    //  PANTALLA DE COMPRA

    public async Task<IActionResult> Create()
    {
        ViewBag.Proveedores = await _context.Proveedor
            .AsNoTracking()
            .Where(p => p.Estado == (int)Estado.Activo)
            .OrderBy(p => p.RazonSocial)
            .ToListAsync();

        ViewBag.EstadosEnvio = EstadosIniciales;
        ViewBag.Usuario = ObtenerNombreUsuario();
        return View();
    }

    //  BUSCAR PRODUCTOS (el precio sugerido es el costo en USD del producto)

    [HttpGet]
    public async Task<IActionResult> BuscarProductos(string? q)
    {
        var query = _context.Producto
            .AsNoTracking()
            .Where(p => p.Estado == (int)Estado.Activo);

        if (!string.IsNullOrWhiteSpace(q))
        {
            q = q.Trim();
            query = query.Where(p => p.Codigo.Contains(q)
                                  || p.Nombre.Contains(q)
                                  || (p.Descripcion != null && p.Descripcion.Contains(q))
                                  || p.IdCategoriaNavigation.Nombre.Contains(q));
        }

        var lista = await query
            .OrderBy(p => p.Nombre)
            .Take(60)
            .Select(p => new
            {
                id = p.Id,
                codigo = p.Codigo,
                nombre = p.Nombre,
                categoria = p.IdCategoriaNavigation.Nombre,
                costo = p.PrecioCostoUsd ?? 0m,
                stock = p.StockActual,
                imagenUrl = p.ImagenUrl
            })
            .ToListAsync();

        return Json(lista);
    }

    //  REGISTRAR COMPRA  POST /Compras/Registrar
    //  Guarda la cabecera (Compra) y todo el detalle (CompraDetalle) en una sola transacción.
    //  Los subtotales y el total se recalculan en el servidor.
    //  Si la compra se registra directamente como "Recibido", el stock sube en ese momento.

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Registrar([FromBody] CompraRegistro? datos)
    {
        if (datos == null || datos.IdProveedor <= 0)
            return Json(new { ok = false, mensaje = "Debe seleccionar un proveedor." });

        if (datos.Detalle == null || datos.Detalle.Count == 0)
            return Json(new { ok = false, mensaje = "La compra debe tener al menos un producto." });

        if (datos.Detalle.Any(i => i.Cantidad <= 0))
            return Json(new { ok = false, mensaje = "Hay cantidades invalidas." });

        if (datos.Detalle.Any(i => i.PrecioUnitario <= 0))
            return Json(new { ok = false, mensaje = "Los precios deben ser mayores a 0." });

        var estadoEnvio = string.IsNullOrWhiteSpace(datos.EstadoEnvio) ? Pendiente : datos.EstadoEnvio.Trim();
        if (!EstadosIniciales.Contains(estadoEnvio))
            return Json(new { ok = false, mensaje = "El estado de envio no es valido." });

        var fecha = datos.Fecha ?? DateOnly.FromDateTime(DateTime.Today);
        if (datos.FechaEstimada.HasValue && datos.FechaEstimada.Value < fecha)
            return Json(new { ok = false, mensaje = "La fecha estimada no puede ser anterior a la fecha de la compra." });

        var tracking = string.IsNullOrWhiteSpace(datos.TrackingNumber) ? null : datos.TrackingNumber.Trim();
        if (tracking != null && tracking.Length > 100)
            return Json(new { ok = false, mensaje = "El numero de tracking no puede superar los 100 caracteres." });

        var observaciones = string.IsNullOrWhiteSpace(datos.Observaciones) ? null : datos.Observaciones.Trim();
        if (observaciones != null && observaciones.Length > 500)
            return Json(new { ok = false, mensaje = "Las observaciones no pueden superar los 500 caracteres." });

        var proveedor = await _context.Proveedor.FindAsync(datos.IdProveedor);
        if (proveedor == null || proveedor.Estado != (int)Estado.Activo)
            return Json(new { ok = false, mensaje = "Proveedor no valido." });

        await using var tx = await _context.Database.BeginTransactionAsync();
        try
        {
            var ids = datos.Detalle.Select(i => i.IdProducto).Distinct().ToList();
            var productos = await _context.Producto
                .Where(p => ids.Contains(p.Id) && p.Estado == (int)Estado.Activo)
                .ToDictionaryAsync(p => p.Id);

            var usuario = ObtenerNombreUsuario();
            var detalles = new List<CompraDetalle>();
            decimal subtotal = 0;

            foreach (var item in datos.Detalle)
            {
                if (!productos.TryGetValue(item.IdProducto, out var prod))
                    return Json(new { ok = false, mensaje = "Un producto de la compra ya no esta disponible." });

                var sub = Math.Round(item.PrecioUnitario * item.Cantidad, 2);
                subtotal += sub;

                // Solo si la compra ya llegó, el stock sube ahora.
                if (estadoEnvio == Recibido)
                    prod.StockActual += item.Cantidad;

                detalles.Add(new CompraDetalle
                {
                    IdProducto = prod.Id,
                    Cantidad = item.Cantidad,
                    PrecioUnitario = Math.Round(item.PrecioUnitario, 2),
                    Subtotal = sub,
                    UsuarioRegistro = usuario,
                    FechaRegistro = DateTime.Now,
                    Estado = (int)Estado.Activo
                });
            }

            var compra = new Compra
            {
                IdProveedor = datos.IdProveedor,
                Fecha = fecha,
                Subtotal = subtotal,
                Total = subtotal,
                TrackingNumber = tracking,
                EstadoEnvio = estadoEnvio,
                FechaEstimada = datos.FechaEstimada,
                Observaciones = observaciones,
                UsuarioRegistro = usuario,
                FechaRegistro = DateTime.Now,
                Estado = (int)Estado.Activo,
                CompraDetalle = detalles
            };

            _context.Compra.Add(compra);
            await _context.SaveChangesAsync();   // cabecera + detalle + stock
            await tx.CommitAsync();

            return Json(new { ok = true, id = compra.Id, stockActualizado = estadoEnvio == Recibido });
        }
        catch (Exception ex)
        {
            await tx.RollbackAsync();
            return Json(new { ok = false, mensaje = "Error al registrar la compra: " + ex.Message });
        }
    }

    //  CAMBIAR ESTADO DE ENVIO (Pendiente -> En camino -> En Aduana)
    //  Para marcar como recibida se usa Recibir; para cancelar, Anular.

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CambiarEstadoEnvio(int id, string estado)
    {
        var compra = await _context.Compra.FirstOrDefaultAsync(c => c.Id == id);
        if (compra == null) return NotFound();

        if (compra.Estado == (int)Estado.Inactivo)
        {
            TempData["Error"] = "La compra esta anulada.";
            return RedirectToAction(nameof(Index));
        }

        if (compra.EstadoEnvio == Recibido)
        {
            TempData["Error"] = "La compra ya fue recibida, no se puede cambiar su estado.";
            return RedirectToAction(nameof(Index));
        }

        if (string.IsNullOrWhiteSpace(estado) || !EstadosSeguimiento.Contains(estado))
        {
            TempData["Error"] = "El estado de envio no es valido.";
            return RedirectToAction(nameof(Index));
        }

        compra.EstadoEnvio = estado;
        await _context.SaveChangesAsync();

        TempData["Ok"] = $"Compra N° {compra.Id}: estado de envio actualizado a '{estado}'.";
        return RedirectToAction(nameof(Index));
    }

    //  RECIBIR: marca la compra como "Recibido" y SUBE el stock de cada producto del detalle

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Recibir(int id)
    {
        var compra = await _context.Compra
            .Include(c => c.CompraDetalle)
                .ThenInclude(d => d.IdProductoNavigation)
            .FirstOrDefaultAsync(c => c.Id == id);

        if (compra == null) return NotFound();

        if (compra.Estado == (int)Estado.Inactivo)
        {
            TempData["Error"] = "La compra esta anulada.";
            return RedirectToAction(nameof(Index));
        }

        if (compra.EstadoEnvio == Recibido)
        {
            TempData["Error"] = "La compra ya fue recibida.";
            return RedirectToAction(nameof(Index));
        }

        await using var tx = await _context.Database.BeginTransactionAsync();
        try
        {
            foreach (var d in compra.CompraDetalle.Where(x => x.Estado == (int)Estado.Activo))
            {
                d.IdProductoNavigation.StockActual += d.Cantidad;
            }

            compra.EstadoEnvio = Recibido;

            await _context.SaveChangesAsync();
            await tx.CommitAsync();

            TempData["Ok"] = $"Compra N° {compra.Id} recibida. Stock actualizado.";
        }
        catch (Exception ex)
        {
            await tx.RollbackAsync();
            TempData["Error"] = "No se pudo marcar como recibida: " + ex.Message;
        }

        return RedirectToAction(nameof(Index));
    }

    //  ANULAR: si ya había sido recibida, se revierte el stock que había sumado

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Anular(int id)
    {
        var compra = await _context.Compra
            .Include(c => c.CompraDetalle)
                .ThenInclude(d => d.IdProductoNavigation)
            .FirstOrDefaultAsync(c => c.Id == id);

        if (compra == null) return NotFound();

        if (compra.Estado == (int)Estado.Inactivo)
        {
            TempData["Error"] = "La compra ya esta anulada.";
            return RedirectToAction(nameof(Index));
        }

        await using var tx = await _context.Database.BeginTransactionAsync();
        try
        {
            if (compra.EstadoEnvio == Recibido)
            {
                foreach (var d in compra.CompraDetalle.Where(x => x.Estado == (int)Estado.Activo))
                {
                    var prod = d.IdProductoNavigation;

                    if (prod.StockActual < d.Cantidad)
                        throw new InvalidOperationException(
                            $"No se puede anular: el stock actual de '{prod.Nombre}' ({prod.StockActual}) " +
                            $"es menor a lo que ingreso con esta compra ({d.Cantidad}). Ya se vendio parte de esa mercaderia.");

                    prod.StockActual -= d.Cantidad;
                }
            }

            foreach (var d in compra.CompraDetalle)
            {
                d.Estado = (int)Estado.Inactivo;
            }

            compra.Estado = (int)Estado.Inactivo;
            compra.EstadoEnvio = Cancelado;

            await _context.SaveChangesAsync();
            await tx.CommitAsync();

            TempData["Ok"] = $"Compra N° {compra.Id} anulada.";
        }
        catch (InvalidOperationException ex)
        {
            await tx.RollbackAsync();
            TempData["Error"] = ex.Message;
        }
        catch (Exception ex)
        {
            await tx.RollbackAsync();
            TempData["Error"] = "No se pudo anular: " + ex.Message;
        }

        return RedirectToAction(nameof(Index));
    }
}

// Datos que envía la pantalla de compras al registrar (solo lo que el usuario elige;
// los subtotales, el total y el stock se calculan en el servidor).
public class CompraRegistro
{
    public int IdProveedor { get; set; }

    public DateOnly? Fecha { get; set; }

    public string? EstadoEnvio { get; set; }

    public string? TrackingNumber { get; set; }

    public DateOnly? FechaEstimada { get; set; }

    public string? Observaciones { get; set; }

    public List<CompraRegistroDetalle> Detalle { get; set; } = new();
}

public class CompraRegistroDetalle
{
    public int IdProducto { get; set; }

    public int Cantidad { get; set; }

    public decimal PrecioUnitario { get; set; }
}
