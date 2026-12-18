

namespace Softpan.Domain.Enums
{
    public enum EstadoPagoEnum
    {
        Pendiente = 1,
        Pagado = 2,
        Fallido = 3,
        Reembolsado = 4,
        PagoReportado = 5,   // Para e-commerce dormido (el cliente reporta, admin verifica). En admin no se usa.
    }
}
