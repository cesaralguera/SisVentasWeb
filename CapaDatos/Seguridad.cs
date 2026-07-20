using System.Security.Cryptography;
using System.Text;

namespace SisVentasWeb.CapaDatos
{
    // ═════════════════════════════════════════════
    // Utilidad centralizada de seguridad para hash de contraseñas.
    // SHA-256 en hex uppercase de 64 caracteres.
    // El mismo algoritmo que usa SQL Server con:
    //   UPPER(CONVERT(VARCHAR(128), HASHBYTES('SHA2_256', password), 2))
    // Se centraliza aquí para que el hash calculado en C# (al crear/
    // editar un trabajador) y el que compara SQL Server (al hacer
    // login, dentro del stored procedure) sean siempre idénticos bit
    // a bit -- si cada lado usara una función distinta, una
    // contraseña válida podría no coincidir nunca.
    // Limitación conocida y documentada (no un descuido): SHA-256
    // sin "salt" es más débil que un hash pensado para contraseñas
    // (como BCrypt/Argon2) frente a ataques de fuerza bruta/rainbow
    // tables si la base de datos llegara a filtrarse. Se mantiene así
    // porque SQL Server no trae BCrypt/Argon2 de forma nativa y
    // agregarlo hubiera implicado una dependencia externa (CLR o
    // función en el servidor) fuera del alcance de este proyecto.
    // ═════════════════════════════════════════════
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
