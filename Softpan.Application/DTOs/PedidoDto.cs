using Softpan.Domain.Enums;

namespace Softpan.Application.DTOs;

public class PedidoDto
{
    public int Id { get; set; }
    public int ClienteOnlineId { get; set; }
    public string ClienteNombre { get; set; } = string.Empty;
    public string ClienteEmail { get; set; } = string.Empty;
    public string? ClienteTelefono { get; set; }
    public DateTime FechaPedido { get; set; }
    public DateTime FechaEntrega { get; set; }
    public string Estado { get; set; } = string.Empty; // "Pendiente", "Confirmado", etc.
    public int EstadoId { get; set; }
    public decimal Total { get; set; }

    // Tipo de entrega
    public string? TipoEntrega { get; set; }      // "Retiro" / "Delivery"
    public int TipoEntregaId { get; set; }
    public decimal CostoEnvio { get; set; }
    public string? DireccionEntrega { get; set; }
    public decimal TotalConEnvio { get; set; }    // Total + CostoEnvio (calculado)

    public string? Observaciones { get; set; }
    //pago
    public string? TipoPago { get; set; }
    public string EstadoPago { get; set; } = string.Empty;
    public decimal? MontoConDescuento { get; set; }
    public string? ReferenciaTransaccion { get; set; }
    public DateTime? FechaPago { get; set; }
    public string? MercadoPagoPreferenceId { get; set; }
    public string? MercadoPagoPaymentId { get; set; }
    public string? PaymentStatus { get; set; }

    public List<PedidoDetalleDto> Detalles { get; set; } = [];
}
// DTO para detalle del pedido
public class PedidoDetalleDto
{
    public int Id { get; set; }
    public int ProductoId { get; set; }
    public string ProductoNombre { get; set; } = string.Empty;
    public string? ProductoImagen { get; set; }
    public string? ProductoCategoria { get; set; }
    public int Cantidad { get; set; }
    public decimal PrecioUnitario { get; set; }
    public decimal Subtotal { get; set; }
}

// DTO para crear pedido
public class CreatePedidoDto
{
    public DateTime FechaEntrega { get; set; }
    public string? Observaciones { get; set; }
    public List<CreatePedidoDetalleDto> Detalles { get; set; } = [];
    public TipoPagoEnum? TipoPago { get; set; }
}

// DTO para detalle al crear pedido
public class CreatePedidoDetalleDto
{
    public int ProductoId { get; set; }
    public int Cantidad { get; set; }
}

// DTO para cambiar estado del pedido (Admin)
public class UpdateEstadoPedidoDto
{
    public int EstadoId { get; set; } // 1=Pendiente, 2=Confirmado, etc.
}

// DTO para lista resumida de pedidos
public class PedidoResumenDto
{
    public int Id { get; set; }
    public string ClienteNombre { get; set; } = string.Empty;
    public string? ClienteEmail { get; set; }
    public DateTime FechaPedido { get; set; }
    public DateTime FechaEntrega { get; set; }
    public string Estado { get; set; } = string.Empty;
    public decimal Total { get; set; }

    public string? TipoEntrega { get; set; }
    public int TipoEntregaId { get; set; }
    public decimal CostoEnvio { get; set; }
    public string? DireccionEntrega { get; set; }
    public decimal TotalConEnvio { get; set; }

    public int CantidadProductos { get; set; }

    public string? TipoPago { get; set; }    
    public string EstadoPago { get; set; } = string.Empty;
    public decimal? MontoConDescuento { get; set; }
    public DateTime? FechaPago { get; set; }
    public string? ReferenciaTransaccion { get; set; }

    public List<PedidoDetalleDto> Detalles { get; set; } = [];
}

// DTO para que el admin cree un pedido en nombre de un cliente (flujo WhatsApp)
public class AdminCreatePedidoDto
{
    public int ClienteId { get; set; }
    public List<AdminPedidoDetalleDto> Detalles { get; set; } = [];
    public TipoEntregaEnum TipoEntrega { get; set; } = TipoEntregaEnum.Retiro;
    public string? DireccionEntrega { get; set; }  // null = usa ClienteOnline.Direccion
    public TipoPagoEnum? TipoPago { get; set; }
    public string? Observaciones { get; set; }
    public DateTime FechaEntrega { get; set; }
    public bool PagoConfirmado { get; set; } = false;
}

public class AdminPedidoDetalleDto
{
    public int ProductoId { get; set; }
    public int Cantidad { get; set; }
}
