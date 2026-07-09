using System.Security.Cryptography;
using System.Text;

namespace SisVentasWeb.CapaDatos
{
    // Utilidad centralizada de seguridad para hash de contraseñas.
    // SHA-256 en hex uppercase de 64 caracteres.
    // El mismo algoritmo que usa SQL Server con:
    //   UPPER(CONVERT(VARCHAR(128), HASHBYTES('SHA2_256', password), 2))
    public static class Seguridad
    {
        public static string HashPassword(string password)
        {
            if (string.IsNullOrEmpty(password)) return "";
            var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(password));
            return Convert.ToHexString(bytes); // Devuelve 64 chars hex UPPERCASE
        }

        // Retorna true si el candidato coincide con el hash almacenado.
        public static bool VerificarPassword(string candidato, string hashAlmacenado)
            => HashPassword(candidato) == hashAlmacenado.ToUpperInvariant();
    }
}
