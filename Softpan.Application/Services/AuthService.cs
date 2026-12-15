using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;
using Softpan.Application.DTOs;
using Softpan.Application.Exceptions;
using Softpan.Application.Interfaces;
using Softpan.Domain.Entities;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;

namespace Softpan.Application.Services;

public class AuthService(
    UserManager<ApplicationUser> userManager,
    SignInManager<ApplicationUser> signInManager,
    IConfiguration configuration,
    IClienteOnlineService clienteOnlineService,
    IEmailService emailService) : IAuthService
{
    // Constantes: evitan magic strings repetidos
    private const string RoleAdmin = "Admin";
    private const string RoleVendedor = "Vendedor";
    private const string RoleCliente = "Cliente";

    private const int RefreshTokenExpiryDays = 30;
    private const int JwtExpiryHours = 1;

    // ── LOGIN ──────────────────────────────────────────────────────────
    // P0-04: usa SignInManager (no UserManager.CheckPasswordAsync).
    // SignInManager incrementa AccessFailedCount en cada fallo y aplica
    // lockout automático al llegar a MaxFailedAccessAttempts (5 en Program.cs).
    public async Task<AuthResponseDto> LoginAsync(LoginDto login)
    {
        var user = await userManager.FindByEmailAsync(login.Email);
        if (user is null)
            throw new UnauthorizedException("Email o contraseña incorrectos");

        var result = await signInManager.CheckPasswordSignInAsync(user,login.Password,lockoutOnFailure: true);

        if (result.IsLockedOut)
            throw new UnauthorizedException(
                "Cuenta bloqueada por múltiples intentos fallidos. Intentá de nuevo en 15 minutos.");

        if (!result.Succeeded)
            throw new UnauthorizedException("Email o contraseña incorrectos");

        return await GenerateAuthResponseAsync(user);
    }

    // ── REGISTROS ──────────────────────────────────────────────────────
    public Task<AuthResponseDto> RegisterAsync(RegisterDto register)
        => RegisterUserAsync(
            email: register.Email,
            password: register.Password,
            firstName: register.FirstName,
            lastName: register.LastName,
            role: RoleVendedor);

    public async Task<AuthResponseDto> RegisterClienteOnlineAsync(RegisterClienteOnlineDto register)
    {
        // Crea el usuario con rol Cliente y su perfil online asociado.
        var response = await RegisterUserAsync(
            email: register.Email,
            password: register.Password,
            firstName: register.Nombre,
            lastName: register.Apellido,
            role: RoleCliente);

        // El perfil online se crea DESPUÉS del usuario (necesita su Id).
        // Si falla acá, el usuario Identity queda huérfano (deuda conocida: P1-02).
        var user = await userManager.FindByEmailAsync(register.Email);
        await clienteOnlineService.CreateAsync(register, user!.Id);

        return response;
    }

    // Helper privado: elimina la duplicación entre los dos Register
    private async Task<AuthResponseDto> RegisterUserAsync(
        string email,
        string password,
        string firstName,
        string lastName,
        string role)
    {
        if (await userManager.FindByEmailAsync(email) is not null)
            throw new BadRequestException("El usuario ya existe");

        var user = new ApplicationUser
        {
            Email = email,
            UserName = email,
            FirstName = firstName,
            LastName = lastName
        };

        var createResult = await userManager.CreateAsync(user, password);
        if (!createResult.Succeeded)
            throw new BadRequestException(
                string.Join(", ", createResult.Errors.Select(e => e.Description)));

        await userManager.AddToRoleAsync(user, role);

        return await GenerateAuthResponseAsync(user);
    }

    // ── REFRESH / REVOKE ───────────────────────────────────────────────
    public async Task<AuthResponseDto> RefreshTokenAsync(RefreshTokenDto refreshTokenDto)
    {
        var principal = GetPrincipalFromExpiredToken(refreshTokenDto.Token);
        var email = principal.FindFirst(ClaimTypes.Email)?.Value;

        if (string.IsNullOrEmpty(email))
            throw new UnauthorizedException("Token inválido");

        var user = await userManager.FindByEmailAsync(email);
        if (user is null || user.RefreshToken != refreshTokenDto.RefreshToken)
            throw new UnauthorizedException("Token inválido");

        if (user.RefreshTokenExpiryTime <= DateTime.UtcNow)
            throw new UnauthorizedException("Refresh token expirado");

        return await GenerateAuthResponseAsync(user);
    }

    public async Task<bool> RevokeTokenAsync(string userId)
    {
        var user = await userManager.FindByIdAsync(userId);
        if (user is null)
            return false;

        user.RefreshToken = null;
        user.RefreshTokenExpiryTime = null;
        await userManager.UpdateAsync(user);

        return true;
    }

    // ── JWT ────────────────────────────────────────────────────────────
    public async Task<string> GenerateJwtTokenAsync(string email)
    {
        var user = await userManager.FindByEmailAsync(email);
        if (user is null)
            throw new NotFoundException("Usuario no encontrado");

        var claims = await BuildClaimsAsync(user);
        return BuildJwtToken(claims);
    }

    // Extraído de GenerateJwtTokenAsync para separar "armar claims" de "firmar token"
    private async Task<List<Claim>> BuildClaimsAsync(ApplicationUser user)
    {
        var roles = await userManager.GetRolesAsync(user);

        return
        [
            new(ClaimTypes.NameIdentifier, user.Id),
            new(ClaimTypes.Email, user.Email!),
            new(ClaimTypes.Name, $"{user.FirstName} {user.LastName}"),
            new(ClaimTypes.Role, roles.FirstOrDefault() ?? string.Empty)
        ];
    }

    private string BuildJwtToken(IEnumerable<Claim> claims)
    {
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(configuration["Jwt:Key"]!));
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            issuer: configuration["Jwt:Issuer"],
            audience: configuration["Jwt:Audience"],
            claims: claims,
            expires: DateTime.UtcNow.AddHours(JwtExpiryHours),
            signingCredentials: creds);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    // ── PASSWORD RESET ─────────────────────────────────────────────────
    public async Task ForgotPasswordAsync(ForgotPasswordDto dto)
    {
        var user = await userManager.FindByEmailAsync(dto.Email);
        if (user is null) return;  // No revelar si el email existe (enumeración)

        var token = await userManager.GeneratePasswordResetTokenAsync(user);
        var baseUrl = configuration["MercadoPago:BaseUrl"] ?? "http://localhost:5173";
        var resetLink = $"{baseUrl}/reset-password?email={Uri.EscapeDataString(dto.Email)}&token={Uri.EscapeDataString(token)}";

        var htmlBody = $"""
        <h2>Recuperación de contraseña</h2>
        <p>Hola {user.FirstName},</p>
        <p>Hacé clic en el siguiente enlace para restablecer tu contraseña:</p>
        <p><a href="{resetLink}">Restablecer contraseña</a></p>
        <p>Si no solicitaste esto, ignorá este mensaje.</p>
        """;

        await emailService.SendEmailAsync(dto.Email, "Recuperación de contraseña", htmlBody);
    }

    public async Task ResetPasswordAsync(ResetPasswordDto dto)
    {
        var user = await userManager.FindByEmailAsync(dto.Email);
        if (user is null)
            throw new BadRequestException("Solicitud inválida");

        var result = await userManager.ResetPasswordAsync(user, dto.Token, dto.NewPassword);
        if (!result.Succeeded)
            throw new BadRequestException(
                string.Join(", ", result.Errors.Select(e => e.Description)));
    }

    // ── HELPERS PRIVADOS ───────────────────────────────────────────────
    private async Task<AuthResponseDto> GenerateAuthResponseAsync(ApplicationUser user)
    {
        var token = await GenerateJwtTokenAsync(user.Email!);
        var refreshToken = GenerateRefreshToken();
        var roles = await userManager.GetRolesAsync(user);

        user.RefreshToken = refreshToken;
        user.RefreshTokenExpiryTime = DateTime.UtcNow.AddDays(RefreshTokenExpiryDays);
        await userManager.UpdateAsync(user);

        return new AuthResponseDto
        {
            Token = token,
            RefreshToken = refreshToken,
            Email = user.Email ?? string.Empty,
            FirstName = user.FirstName,
            LastName = user.LastName,
            Roles = roles,
            ExpiresAt = DateTime.UtcNow.AddHours(JwtExpiryHours)
        };
    }

    private static string GenerateRefreshToken()
    {
        var randomNumber = new byte[64];
        using var rng = RandomNumberGenerator.Create();
        rng.GetBytes(randomNumber);
        return Convert.ToBase64String(randomNumber);
    }

    // Valida el token SIN chequear expiración (para refresh).
    // El bloque TokenValidationParameters se extrae para leer mejor.
    private ClaimsPrincipal GetPrincipalFromExpiredToken(string token)
    {
        var parameters = BuildTokenValidationParameters(validateLifetime: false);
        var handler = new JwtSecurityTokenHandler();
        var principal = handler.ValidateToken(token, parameters, out var securityToken);

        if (securityToken is not JwtSecurityToken jwt ||
            !jwt.Header.Alg.Equals(SecurityAlgorithms.HmacSha256, StringComparison.InvariantCultureIgnoreCase))
        {
            throw new UnauthorizedException("Token inválido");
        }

        return principal;
    }

    private TokenValidationParameters BuildTokenValidationParameters(bool validateLifetime) => new()
    {
        ValidateIssuer = true,
        ValidateAudience = true,
        ValidateLifetime = validateLifetime,
        ValidateIssuerSigningKey = true,
        ValidIssuer = configuration["Jwt:Issuer"],
        ValidAudience = configuration["Jwt:Audience"],
        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(configuration["Jwt:Key"]!))
    };
}

