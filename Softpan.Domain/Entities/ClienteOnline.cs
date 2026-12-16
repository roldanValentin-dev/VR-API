using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Softpan.Domain.Entities;

public class ClienteOnline
{
    public int Id { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public string Apellido { get; set; } = string.Empty;

    // Email ahora es opcional (cliente de WhatsApp no tiene email)
    public string? Email { get; set; }

    // Teléfono ahora es required + único (identificador del cliente)
    public string Telefono { get; set; } = string.Empty;

    // Dirección ahora es required
    public string Direccion { get; set; } = string.Empty;

    // Vinculación con Identity ahora es opcional (cliente de WhatsApp no tiene cuenta)
    public string? UsuarioIdentityId { get; set; }
    public ApplicationUser? Usuario { get; set; }

    public DateTime FechaRegistro { get; set; } = DateTime.UtcNow;
    public bool Activo { get; set; } = true;


    public ICollection<Pedido> Pedidos { get; set; } = new List<Pedido>();

}
