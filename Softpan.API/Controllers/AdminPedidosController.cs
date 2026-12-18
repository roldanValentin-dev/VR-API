using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Softpan.Application.DTOs;
using Softpan.Application.Interfaces;

namespace Softpan.API.Controllers;

[Authorize(Roles = "Admin")]
[ApiController]
[Route("api/admin")]
public class AdminPedidosController(
    IPedidoService pedidoService,
    IClienteOnlineService clienteOnlineService) : ControllerBase
{
    // GET /api/admin/clientes/buscar?telefono=3814567890
    [HttpGet("clientes/buscar")]
    public async Task<IActionResult> BuscarClientePorTelefono([FromQuery] string telefono)
    {
        if (string.IsNullOrWhiteSpace(telefono))
            return BadRequest(new { message = "El teléfono es requerido" });

        var cliente = await clienteOnlineService.BuscarPorTelefonoAsync(telefono);

        if (cliente == null)
            return NotFound(new { message = "Cliente no encontrado" });

        return Ok(cliente);
    }

    // POST /api/admin/clientes
    [HttpPost("clientes")]
    public async Task<IActionResult> CrearCliente([FromBody] CreateClienteWhatsAppDto dto)
    {
        var cliente = await clienteOnlineService.CreateClienteWhatsAppAsync(dto);
        return Created($"api/admin/clientes/buscar?telefono={cliente.Telefono}", cliente);
    }

    // POST /api/admin/pedidos
    [HttpPost("pedidos")]
    public async Task<IActionResult> CrearPedido([FromBody] AdminCreatePedidoDto dto)
    {
        var pedido = await pedidoService.CreatePedidoAdminAsync(dto);
        return Created($"api/pedidos/detalle/{pedido.Id}", pedido);
    }
}
