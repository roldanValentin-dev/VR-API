# VR-API — Sistema de Gestión y Ventas Online para Comercios

<div align="center">

![.NET 8](https://img.shields.io/badge/.NET-8.0-512BD4?style=for-the-badge&logo=dotnet&logoColor=white)
![PostgreSQL 16](https://img.shields.io/badge/PostgreSQL-16-316192?style=for-the-badge&logo=postgresql&logoColor=white)
![Docker](https://img.shields.io/badge/Docker-2496ED?style=for-the-badge&logo=docker&logoColor=white)
![Clean Architecture](https://img.shields.io/badge/Clean-Architecture-green?style=for-the-badge)
![EF Core 8](https://img.shields.io/badge/EF%20Core-8-512BD4?style=for-the-badge&logo=entityframework&logoColor=white)
![JWT](https://img.shields.io/badge/JWT-000000?style=for-the-badge&logo=JSON%20web%20tokens&logoColor=white)

</div>

.NET 8 · PostgreSQL · Docker · Clean Architecture

API backend en .NET 8 que permite a pequeños comercios tener su tienda online con catálogo, carrito, pedidos y pagos.

## ¿Qué es?

API REST para gestión de pedidos online en comercios gastronómicos. Expone dos caras según el rol del usuario: el cliente online ve la tienda; el admin ve productos, pedidos y configuración.

**Funcionalidades principales:**

- Catálogo público de productos con fotos, precios y categorías
- Carrito de compras persistente por cliente
- Checkout con retiro o envío
- Gestión de pedidos con seguimiento de estado
- Productos en oferta y retiro inmediato
- Costo de envío configurable (tarifa fija + mínimo gratis)
- Autenticación con JWT + refresh tokens
- Recuperación de contraseña

## Evolución del Proyecto

El sistema arrancó como POS para una pastelería con venta mayorista y creció hacia una tienda online. Hoy la API es una sola con Clean Architecture.

### Fase 1 — POS y Gestión Interna (original)
- Clientes mayoristas con precios personalizados
- Ventas B2B con control de deudas y pagos parciales
- Registro de pagos aplicados a múltiples ventas
- Productos con stock y alertas
- Reportes de ventas

### Fase 2 — Tienda Online (activa)
- Catálogo público con búsqueda y filtros
- Carrito persistente
- Checkout con retiro o envío
- Pedidos online con estados
- Autenticación de clientes

### Fase 3 — Unificación (hoy)
- Una sola API con roles (Admin, Vendedor, Cliente)
- Clean Architecture en 4 capas
- Docker + Docker Compose

## Arquitectura

```text
┌─────────────────────────────────────────┐
│ API                                     │
│ Controllers · Middlewares               │
│ (Presentación)                          │
└────────────────────┬────────────────────┘
                     │
┌────────────────────▼────────────────────┐
│ Application                             │
│ Services · DTOs · Validators            │
│ (Casos de Uso)                          │
└────────────────────┬────────────────────┘
                     │
┌────────────────────▼────────────────────┐
│ Infrastructure                          │
│ Repositories · DbContext · Migrations   │
│ (Acceso a Datos)                        │
└────────────────────┬────────────────────┘
                     │
┌────────────────────▼────────────────────┐
│ Domain                                  │
│ Entities · Enums · Business Logic       │
│ (Lógica de Negocio)                     │
└─────────────────────────────────────────┘
```

**Flujo de una petición:** `Cliente → API → Application → Domain → Infrastructure → PostgreSQL 16`

> Los nombres internos de los proyectos mantienen un prefijo histórico que será unificado en una próxima etapa. La estructura de capas es la que se muestra arriba.

[Ver diagrama interactivo (Archify)](.archify/architecture-vr-api-20261211/vr-api-architecture.html)

## Stack Tecnológico

| Capa | Tecnología |
|---|---|
| Framework | .NET 8 (LTS) |
| ORM | Entity Framework Core 8 |
| Base de datos | PostgreSQL 16 |
| Autenticación | ASP.NET Core Identity + JWT |
| Validación | FluentValidation |
| Mapeo | Mapster |
| Logging | Serilog |
| Contenedores | Docker + Docker Compose |
| Email | MailKit + SMTP |
| Imágenes | Cloudinary (previsto) |

## Características

### Tienda Online
- Catálogo público con búsqueda y filtros por categoría
- Productos con retiro inmediato u oferta
- Carrito persistente por cliente
- Checkout con retiro local o envío a domicilio
- Costo de envío configurable

### Pedidos
- 6 estados de pedido (Pendiente → Entregado)
- 3 formas de pago (Efectivo, Transferencia, Mercado Pago)
- Seguimiento de estado de pago
- Cancelación por el cliente
- Historial completo

### Seguridad
- JWT con refresh tokens
- Roles (Admin, Vendedor, Cliente)
- Rate limiting
- Validación de entrada con FluentValidation

## Endpoints principales

### Públicos
| Método | Ruta | Descripción |
|---|---|---|
| GET | `/health` | Health check |
| GET | `/api/catalogo/productos` | Listar productos activos |
| GET | `/api/catalogo/productos/buscar?q=` | Buscar productos |
| GET | `/api/catalogo/categorias` | Listar categorías |

### Auth
| Método | Ruta | Descripción |
|---|---|---|
| POST | `/api/auth/login` | Iniciar sesión |
| POST | `/api/auth/register-cliente` | Registrar cliente online |
| POST | `/api/auth/refresh` | Renovar token |
| POST | `/api/auth/forgot-password` | Solicitar reset |

### Pedidos
| Método | Ruta | Descripción |
|---|---|---|
| POST | `/api/pedidos` | Crear pedido |
| GET | `/api/pedidos/mis-pedidos` | Listar mis pedidos |
| PUT | `/api/pedidos/{id}/cancelar` | Cancelar pedido |

## Instalación

```bash
git clone https://github.com/roldanValentin-dev/VR-API.git
cd VR-API
docker-compose up -d
```

API: `http://localhost:7097`  
Swagger: `http://localhost:7097/swagger`

---

> *"Hazlo funcionar, hazlo bien, hazlo rápido."*  
> — Kent Beck
