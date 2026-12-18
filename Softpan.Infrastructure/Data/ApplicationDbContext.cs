

using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Softpan.Domain.Entities;
using Softpan.Domain.Enums;

namespace Softpan.Infrastructure.Data;

public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options)
    {

    }
    public DbSet<Cliente> Clientes { get; set; }
    public DbSet<Producto> Productos { get; set; }
    public DbSet<Venta> Ventas { get; set; }
    public DbSet<DetalleVenta> DetalleVentas { get; set; }
    public DbSet<Pago> Pagos { get; set; }
    public DbSet<PagoVenta> PagoVentas { get; set; }

    public DbSet<PrecioCliente> PrecioClientes { get; set; }

    // NUEVOS DbSets
    public DbSet<ClienteOnline> ClientesOnline { get; set; }
    public DbSet<Pedido> Pedidos { get; set; }
    public DbSet<PedidoDetalle> PedidoDetalles { get; set; }
    public DbSet<ProductoImagen> ProductoImagenes { get; set; }
    public DbSet<AuditLog> AuditLogs { get; set; }
    public DbSet<ConfiguracionPago> ConfiguracionesPago { get; set; }
    public DbSet<DatosBancarios> DatosBancarios { get; set; }
    public DbSet<DireccionRetiro> DireccionesRetiro { get; set; }


    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Cliente>(entity =>
        {
            entity.HasKey(c => c.Id);
            entity.Property(c => c.Nombre).IsRequired().HasMaxLength(60);
            entity.Property(c => c.Telefono).HasMaxLength(20);
            entity.Property(c => c.Direccion).HasMaxLength(50);
            entity.Property(c => c.TipoCliente).HasConversion<int>();
            entity.Property(c => c.Activo).HasDefaultValue(true);
            entity.HasMany(c => c.Ventas).WithOne(v => v.Cliente).HasForeignKey(v => v.ClienteId).OnDelete(DeleteBehavior.Restrict);
            entity.HasMany(c => c.PreciosClientes).WithOne(v => v.Cliente).HasForeignKey(v => v.ClienteId).OnDelete(DeleteBehavior.Cascade);

        });
        modelBuilder.Entity<Producto>(entity =>
        {
            entity.HasKey(p => p.Id);
            entity.Property(p => p.Nombre).IsRequired().HasMaxLength(60);
            entity.Property(p => p.Descripcion).HasMaxLength(100);
            entity.Property(p => p.Categoria).HasMaxLength(50).IsRequired(false);
            entity.Property(p => p.ImagenUrl).HasMaxLength(500).IsRequired(false);
            entity.Property(p => p.Stock).HasDefaultValue(0);
            entity.Property(p => p.StockMinimo).HasDefaultValue(5);
            entity.Property(p => p.Activo).HasDefaultValue(true);
            entity.Property(p => p.PrecioBase).HasColumnType("decimal(18,2)");

            // Índices para performance
            entity.HasIndex(p => p.Categoria);
            entity.HasIndex(p => p.Activo);
            entity.HasIndex(p => p.Nombre);

            entity.HasMany(p => p.DetallesVenta).WithOne(dv => dv.Producto).HasForeignKey(dv => dv.ProductoId).OnDelete(DeleteBehavior.Restrict);
            entity.HasMany(p => p.PreciosPersonalizados).WithOne(v => v.Producto).HasForeignKey(v => v.ProductoId).OnDelete(DeleteBehavior.Cascade);
            entity.HasMany(p => p.Imagenes).WithOne(i => i.Producto).HasForeignKey(i => i.ProductoId).OnDelete(DeleteBehavior.Cascade);
        });
        modelBuilder.Entity<Venta>(entity =>
        {
            entity.HasKey(v => v.Id);
            entity.Property(v => v.MontoTotal).HasColumnType("decimal(18,2)");
            entity.Property(v => v.MontoPagado).HasColumnType("decimal(18,2)");
            entity.Property(v => v.Estado).HasConversion<int>();
            entity.HasMany(v => v.DetallesVenta).WithOne(dv => dv.Venta).HasForeignKey(dv => dv.VentaId).OnDelete(DeleteBehavior.Cascade);
            entity.HasMany(v => v.PagosVenta).WithOne(dv => dv.Venta).HasForeignKey(dv => dv.VentaId).OnDelete(DeleteBehavior.Cascade);

        });
        modelBuilder.Entity<PrecioCliente>(entity =>
        {
            entity.HasKey(pc => pc.Id);

            entity.Property(pc => pc.Precio)
                .HasColumnType("decimal(18,2)");
            entity.HasIndex(pc => new { pc.ClienteId, pc.ProductoId })
                .IsUnique();
        });

        modelBuilder.Entity<Pago>(entity =>
        {
            entity.HasKey(p => p.Id);
            entity.Property(p => p.Monto).HasColumnType("decimal(18,2)");
            entity.Property(p => p.Observaciones).HasMaxLength(500);
            entity.Property(p => p.TipoPago).HasConversion<int>();
            entity.HasOne(p => p.Cliente).WithMany().HasForeignKey(p => p.ClienteId).OnDelete(DeleteBehavior.Restrict);
            entity.HasMany(p => p.PagosAplicado).WithOne(pv => pv.Pago).HasForeignKey(pv => pv.PagoId).OnDelete(DeleteBehavior.Cascade);
        });
        modelBuilder.Entity<DetalleVenta>(entity =>
        {
            entity.HasKey(dv => dv.Id);

            entity.Property(dv => dv.PrecioUnitario)
                .HasColumnType("decimal(18,2)");

            entity.Ignore(dv => dv.Subtotal);  // No se guarda en BD
        });
        modelBuilder.Entity<PagoVenta>(entity =>
        {
            entity.HasKey(pv => pv.Id);

            entity.Property(pv => pv.MontoAplicado)
                .HasColumnType("decimal(18,2)");

            entity.HasIndex(pv => new { pv.PagoId, pv.VentaId });
        });

        modelBuilder.Entity<ClienteOnline>(entity =>
            {
                entity.HasKey(c => c.Id);
                entity.Property(c => c.Nombre).IsRequired().HasMaxLength(100);
                entity.Property(c => c.Apellido).IsRequired().HasMaxLength(100);

                // Email opcional (cliente de WhatsApp no tiene)
                entity.Property(c => c.Email).HasMaxLength(100);

                // Teléfono required + único (identificador del cliente)
                entity.Property(c => c.Telefono).IsRequired().HasMaxLength(25);
                entity.HasIndex(c => c.Telefono).IsUnique();

                // Dirección required
                entity.Property(c => c.Direccion).IsRequired().HasMaxLength(200);

                // UsuarioIdentityId opcional (cliente de WhatsApp no tiene cuenta)
                entity.Property(c => c.UsuarioIdentityId).HasMaxLength(450);

                // Postgres permite múltiples NULL en un índice único.
                // Los clientes de WhatsApp con Email=null y UsuarioIdentityId=null no colisionan.
                entity.HasIndex(c => c.Email).IsUnique();
                entity.HasIndex(c => c.UsuarioIdentityId).IsUnique();

                // Relación con ApplicationUser ahora es opcional
                entity.HasOne(c => c.Usuario)
                    .WithMany()
                    .HasForeignKey(c => c.UsuarioIdentityId)
                    .IsRequired(false)
                    .OnDelete(DeleteBehavior.Restrict);
            });


        // Configuración Pedido
        modelBuilder.Entity<Pedido>(entity =>
        {
            entity.HasKey(p => p.Id);
            entity.Property(p => p.Total).HasColumnType("decimal(18,2)");
            entity.Property(p => p.Estado).HasConversion<int>();
            entity.Property(p => p.StockDescontado).HasDefaultValue(false);
            entity.Property(p => p.Observaciones).HasMaxLength(500);

            // Tipo de entrega
            entity.Property(p => p.TipoEntrega).HasConversion<int>().HasDefaultValue(TipoEntregaEnum.Retiro);
            entity.Property(p => p.CostoEnvio).HasColumnType("decimal(18,2)").HasDefaultValue(0m);
            entity.Property(p => p.DireccionEntrega).HasMaxLength(200);

            // Configuración de campos de pago
            entity.Property(p => p.TipoPago).HasConversion<int?>();
            entity.Property(p => p.EstadoPago).HasConversion<int>();
            entity.Property(p => p.MontoConDescuento).HasColumnType("decimal(18,2)");
            entity.Property(p => p.MercadoPagoPreferenceId).HasMaxLength(100);
            entity.Property(p => p.MercadoPagoPaymentId).HasMaxLength(100);
            entity.Property(p => p.PaymentGateway).HasMaxLength(50);
            entity.Property(p => p.PaymentStatus).HasMaxLength(50);
            entity.Property(p => p.PaymentStatusDetails).HasMaxLength(100);
            entity.Property(p => p.ReferenciaTransaccion).HasMaxLength(100);

            // Índices para performance
            entity.HasIndex(p => p.FechaPedido);
            entity.HasIndex(p => new { p.ClienteOnlineId, p.Estado });
            entity.HasIndex(p => p.MercadoPagoPreferenceId);

            // Relación con ClienteOnline
            entity.HasOne(p => p.ClienteOnline)
                .WithMany(c => c.Pedidos)
                .HasForeignKey(p => p.ClienteOnlineId)
                .OnDelete(DeleteBehavior.Restrict);
            // Relación con Detalles
            entity.HasMany(p => p.Detalles)
                .WithOne(d => d.Pedido)
                .HasForeignKey(d => d.PedidoId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        // Configuración PedidoDetalle
        modelBuilder.Entity<PedidoDetalle>(entity =>
        {
            entity.HasKey(pd => pd.Id);
            entity.Property(pd => pd.PrecioUnitario).HasColumnType("decimal(18,2)");
            entity.Ignore(pd => pd.Subtotal); // No se guarda en BD, es calculado

            // Relación con Producto
            entity.HasOne(pd => pd.Producto)
                .WithMany()
                .HasForeignKey(pd => pd.ProductoId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        // Configuración ProductoImagen
        modelBuilder.Entity<ProductoImagen>(entity =>
        {
            entity.HasKey(pi => pi.Id);
            entity.Property(pi => pi.Url).IsRequired().HasMaxLength(500);
            entity.Property(pi => pi.Orden).HasDefaultValue(0);
            entity.Property(pi => pi.EsPrincipal).HasDefaultValue(false);

            // Índice para ordenar imágenes
            entity.HasIndex(pi => new { pi.ProductoId, pi.Orden });
        });

        // Configuración AuditLog
        modelBuilder.Entity<AuditLog>(entity =>
        {
            entity.HasKey(a => a.Id);
            entity.Property(a => a.UserId).IsRequired().HasMaxLength(450);
            entity.Property(a => a.UserEmail).IsRequired().HasMaxLength(100);
            entity.Property(a => a.Action).IsRequired().HasMaxLength(100);
            entity.Property(a => a.Entity).IsRequired().HasMaxLength(100);
            entity.Property(a => a.Details).HasMaxLength(1000);
            entity.Property(a => a.IpAddress).HasMaxLength(50);
            entity.Property(a => a.Timestamp).HasDefaultValueSql("CURRENT_TIMESTAMP");

            // Índices para búsquedas frecuentes
            entity.HasIndex(a => a.UserId);
            entity.HasIndex(a => a.Entity);
            entity.HasIndex(a => a.Timestamp);
        });

        // Configuración ConfiguracionPago
        modelBuilder.Entity<ConfiguracionPago>(entity =>
        {
            entity.HasKey(c => c.Id);
            entity.Property(c => c.Clave).IsRequired().HasMaxLength(100);
            entity.Property(c => c.Valor).IsRequired().HasMaxLength(500);
            entity.Property(c => c.Descripcion).HasMaxLength(255);
            entity.HasIndex(c => c.Clave).IsUnique();
        });

        // Configuración DatosBancarios
        modelBuilder.Entity<DatosBancarios>(entity =>
        {
            entity.HasKey(d => d.Id);
            entity.Property(d => d.Banco).IsRequired().HasMaxLength(100);
            entity.Property(d => d.Titular).IsRequired().HasMaxLength(200);
            entity.Property(d => d.TipoCuenta).IsRequired().HasMaxLength(50);
            entity.Property(d => d.NumeroCuenta).IsRequired().HasMaxLength(100);
            entity.Property(d => d.CVU).HasMaxLength(100);
            entity.Property(d => d.Alias).HasMaxLength(100);
        });

        // Configuración DireccionRetiro
        modelBuilder.Entity<DireccionRetiro>(entity =>
        {
            entity.HasKey(d => d.Id);
            entity.Property(d => d.Direccion).IsRequired().HasMaxLength(300);
            entity.Property(d => d.HorarioInicio).HasMaxLength(50);
            entity.Property(d => d.HorarioFin).HasMaxLength(50);
            entity.Property(d => d.Telefono).HasMaxLength(50);
        });

    }

}
