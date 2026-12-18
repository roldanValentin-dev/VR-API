
using Softpan.Domain.Enums;

namespace Softpan.Domain.Entities;

public class Pedido
{
    public int Id { get; set; }
    public int ClienteOnlineId { get; set; }
    public ClienteOnline ClienteOnline { get; set; } = null!;

    //fechas
    public DateTime FechaPedido { get; set; } = DateTime.UtcNow;
    public DateTime FechaEntrega { get; set; }
    public DateTime? FechaCancelacion { get; set; }

    //estaddo y totales

    public EstadoPedidoEnum Estado { get; set; } = EstadoPedidoEnum.Pendiente;
    public bool StockDescontado { get; set; } = false;

    public decimal Total { get; set; }

    // Tipo de entrega
    public TipoEntregaEnum TipoEntrega { get; set; } = TipoEntregaEnum.Retiro;
    public decimal CostoEnvio { get; set; } = 0;
    public string? DireccionEntrega { get; set; }  // null = usa ClienteOnline.Direccion

    public string? Observaciones { get; set; }

    //campos de pago
    public TipoPagoEnum? TipoPago { get; set; }
    public EstadoPagoEnum EstadoPago { get; set; } = EstadoPagoEnum.Pendiente;
    public decimal? MontoConDescuento { get; set; }
    public string? ReferenciaTransaccion { get; set; }
    public DateTime? FechaPago { get; set; }

    //Campos de mercado Pago 
    public string? MercadoPagoPreferenceId { get; set; }
    public string? MercadoPagoPaymentId { get; set; }
    public string? PaymentGateway { get; set; }
    public string? PaymentStatus { get; set; }
    public string? PaymentStatusDetails { get; set; }
    public DateTime? PaymentFechaActualizado { get; set; }


    public ICollection<PedidoDetalle> Detalles { get; set; } = [];

    // Método de negocio
    public void CalcularTotal()
    {
        Total = Detalles.Sum(d => d.Subtotal);
    }

    private static readonly Dictionary<EstadoPedidoEnum, EstadoPedidoEnum[]> TransicionesValidas = new()
    {
        [EstadoPedidoEnum.Pendiente] = [EstadoPedidoEnum.Confirmado, EstadoPedidoEnum.Cancelado],
        [EstadoPedidoEnum.Confirmado] = [EstadoPedidoEnum.EnPreparacion, EstadoPedidoEnum.Cancelado],
        [EstadoPedidoEnum.EnPreparacion] = [EstadoPedidoEnum.Listo, EstadoPedidoEnum.Cancelado],
        [EstadoPedidoEnum.Listo] = [EstadoPedidoEnum.Entregado, EstadoPedidoEnum.Cancelado],
        [EstadoPedidoEnum.Entregado] = [],
        [EstadoPedidoEnum.Cancelado] = [],
    };

    public bool PuedeTransicionarA(EstadoPedidoEnum nuevoEstado)
        => TransicionesValidas.TryGetValue(Estado, out var permitidos)
           && permitidos.Contains(nuevoEstado);


    public bool PuedeCancelarse() => PuedeTransicionarA(EstadoPedidoEnum.Cancelado);

    public bool EsPagoConfirmado() => EstadoPago == EstadoPagoEnum.Pagado;
}
