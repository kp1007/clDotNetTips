using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

namespace DotNetTips.Core.Security;

/// <summary>
/// Demonstrates security best practices including input validation, cryptography,
/// password hashing, and common vulnerability prevention.
/// </summary>
public static class SecurityBestPractices
{
    #region Input Validation

    /// <summary>
    /// Input validation to prevent injection attacks.
    /// ALWAYS validate and sanitize user input.
    /// </summary>
    public static class InputValidation
    {
        /// <summary>
        /// Email validation using regex.
        /// </summary>
        public static bool IsValidEmail(string email)
        {
            if (string.IsNullOrWhiteSpace(email))
                return false;

            var emailPattern = @"^[^@\s]+@[^@\s]+\.[^@\s]+$";
            return Regex.IsMatch(email, emailPattern, RegexOptions.IgnoreCase, TimeSpan.FromMilliseconds(100));
        }

        /// <summary>
        /// Sanitize HTML to prevent XSS attacks.
        /// </summary>
        public static string SanitizeHtml(string input)
        {
            if (string.IsNullOrEmpty(input))
                return string.Empty;

            // Remove potentially dangerous tags and attributes
            var dangerous = new[] { "<script", "<iframe", "<object", "<embed", "javascript:", "onerror=" };

            var sanitized = input;
            foreach (var pattern in dangerous)
            {
                sanitized = Regex.Replace(sanitized, pattern, "", RegexOptions.IgnoreCase);
            }

            return sanitized;
        }

        /// <summary>
        /// Validate file upload to prevent malicious files.
        /// </summary>
        public static bool IsValidFileUpload(string fileName, Stream fileStream, long maxSizeBytes = 10_000_000)
        {
            if (string.IsNullOrWhiteSpace(fileName))
                return false;

            // Check file size
            if (fileStream.Length > maxSizeBytes)
                return false;

            // Whitelist allowed extensions
            var allowedExtensions = new[] { ".jpg", ".jpeg", ".png", ".gif", ".pdf", ".docx" };
            var extension = Path.GetExtension(fileName).ToLowerInvariant();

            if (!allowedExtensions.Contains(extension))
                return false;

            // Additional: Check file signature (magic numbers) for images
            // This prevents disguised malicious files

            return true;
        }

        /// <summary>
        /// SQL injection prevention: NEVER concatenate user input in SQL.
        /// ALWAYS use parameterized queries.
        /// </summary>
        public static class SqlInjectionPrevention
        {
            // BAD: Vulnerable to SQL injection
            public static string GetUserBad(string username)
            {
                return $"SELECT * FROM Users WHERE Username = '{username}'"; // DON'T DO THIS!
            }

            // GOOD: Use parameterized queries
            // Example with ADO.NET:
            // using var cmd = new SqlCommand("SELECT * FROM Users WHERE Username = @username", connection);
            // cmd.Parameters.AddWithValue("@username", username);

            // Or use EF Core (automatically parameterized)
        }
    }

    #endregion

    #region Password Hashing

    /// <summary>
    /// Password hashing using modern algorithms.
    /// NEVER store passwords in plain text!
    /// </summary>
    public static class PasswordSecurity
    {
        /// <summary>
        /// Hash password using PBKDF2 (recommended).
        /// Iterations: 100,000+ for good security/performance balance.
        /// </summary>
        public static string HashPassword(string password)
        {
            const int saltSize = 32; // 256 bits
            const int hashSize = 32; // 256 bits
            const int iterations = 100_000;

            // Generate random salt
            var salt = RandomNumberGenerator.GetBytes(saltSize);

            // Hash password
            var hash = Rfc2898DeriveBytes.Pbkdf2(
                password,
                salt,
                iterations,
                HashAlgorithmName.SHA256,
                hashSize);

            // Combine salt + hash for storage
            var hashBytes = new byte[saltSize + hashSize];
            Array.Copy(salt, 0, hashBytes, 0, saltSize);
            Array.Copy(hash, 0, hashBytes, saltSize, hashSize);

            return Convert.ToBase64String(hashBytes);
        }

        /// <summary>
        /// Verify password against hash.
        /// </summary>
        public static bool VerifyPassword(string password, string hashedPassword)
        {
            const int saltSize = 32;
            const int hashSize = 32;
            const int iterations = 100_000;

            try
            {
                var hashBytes = Convert.FromBase64String(hashedPassword);

                if (hashBytes.Length != saltSize + hashSize)
                    return false;

                // Extract salt
                var salt = new byte[saltSize];
                Array.Copy(hashBytes, 0, salt, 0, saltSize);

                // Extract stored hash
                var storedHash = new byte[hashSize];
                Array.Copy(hashBytes, saltSize, storedHash, 0, hashSize);

                // Compute hash of input password
                var computedHash = Rfc2898DeriveBytes.Pbkdf2(
                    password,
                    salt,
                    iterations,
                    HashAlgorithmName.SHA256,
                    hashSize);

                // Constant-time comparison to prevent timing attacks
                return CryptographicOperations.FixedTimeEquals(storedHash, computedHash);
            }
            catch
            {
                return false;
            }
        }

        /// <summary>
        /// Generate cryptographically secure random token.
        /// Use for: Password reset tokens, API keys, session tokens.
        /// </summary>
        public static string GenerateSecureToken(int lengthBytes = 32)
        {
            var tokenBytes = RandomNumberGenerator.GetBytes(lengthBytes);
            return Convert.ToBase64String(tokenBytes);
        }
    }

    #endregion

    #region Encryption

    /// <summary>
    /// Data encryption using AES-256-GCM (recommended).
    /// GCM provides both confidentiality and authenticity.
    /// </summary>
    public static class EncryptionHelper
    {
        private const int KeySize = 32; // 256 bits
        private const int NonceSize = 12; // 96 bits (recommended for GCM)
        private const int TagSize = 16; // 128 bits

        /// <summary>
        /// Encrypt data using AES-256-GCM.
        /// </summary>
        public static string Encrypt(string plaintext, byte[] key)
        {
            if (key.Length != KeySize)
                throw new ArgumentException($"Key must be {KeySize} bytes", nameof(key));

            var plaintextBytes = Encoding.UTF8.GetBytes(plaintext);
            var nonce = RandomNumberGenerator.GetBytes(NonceSize);
            var ciphertext = new byte[plaintextBytes.Length];
            var tag = new byte[TagSize];

            using var aesGcm = new AesGcm(key, TagSize);
            aesGcm.Encrypt(nonce, plaintextBytes, ciphertext, tag);

            // Combine nonce + tag + ciphertext
            var result = new byte[NonceSize + TagSize + ciphertext.Length];
            Buffer.BlockCopy(nonce, 0, result, 0, NonceSize);
            Buffer.BlockCopy(tag, 0, result, NonceSize, TagSize);
            Buffer.BlockCopy(ciphertext, 0, result, NonceSize + TagSize, ciphertext.Length);

            return Convert.ToBase64String(result);
        }

        /// <summary>
        /// Decrypt data using AES-256-GCM.
        /// </summary>
        public static string Decrypt(string encryptedData, byte[] key)
        {
            if (key.Length != KeySize)
                throw new ArgumentException($"Key must be {KeySize} bytes", nameof(key));

            var data = Convert.FromBase64String(encryptedData);

            if (data.Length < NonceSize + TagSize)
                throw new ArgumentException("Invalid encrypted data");

            // Extract components
            var nonce = new byte[NonceSize];
            var tag = new byte[TagSize];
            var ciphertext = new byte[data.Length - NonceSize - TagSize];

            Buffer.BlockCopy(data, 0, nonce, 0, NonceSize);
            Buffer.BlockCopy(data, NonceSize, tag, 0, TagSize);
            Buffer.BlockCopy(data, NonceSize + TagSize, ciphertext, 0, ciphertext.Length);

            var plaintext = new byte[ciphertext.Length];

            using var aesGcm = new AesGcm(key, TagSize);
            aesGcm.Decrypt(nonce, ciphertext, tag, plaintext);

            return Encoding.UTF8.GetString(plaintext);
        }

        /// <summary>
        /// Generate encryption key from password (for user-encrypted data).
        /// </summary>
        public static byte[] DeriveKeyFromPassword(string password, byte[] salt)
        {
            const int iterations = 100_000;
            return Rfc2898DeriveBytes.Pbkdf2(
                password,
                salt,
                iterations,
                HashAlgorithmName.SHA256,
                KeySize);
        }
    }

    #endregion

    #region Hashing

    /// <summary>
    /// Cryptographic hashing for data integrity.
    /// Use for: File checksums, data verification, digital signatures.
    /// </summary>
    public static class HashingHelper
    {
        /// <summary>
        /// Compute SHA-256 hash of string.
        /// </summary>
        public static string ComputeSha256(string input)
        {
            var bytes = Encoding.UTF8.GetBytes(input);
            var hash = SHA256.HashData(bytes);
            return Convert.ToHexString(hash).ToLowerInvariant();
        }

        /// <summary>
        /// Compute SHA-256 hash of file.
        /// Efficient for large files using streaming.
        /// </summary>
        public static async Task<string> ComputeFileSha256Async(Stream fileStream)
        {
            var hash = await SHA256.HashDataAsync(fileStream);
            return Convert.ToHexString(hash).ToLowerInvariant();
        }

        /// <summary>
        /// Compute HMAC-SHA256 for message authentication.
        /// Use for: API signatures, webhook verification.
        /// </summary>
        public static string ComputeHmacSha256(string message, byte[] key)
        {
            var messageBytes = Encoding.UTF8.GetBytes(message);
            var hash = HMACSHA256.HashData(key, messageBytes);
            return Convert.ToHexString(hash).ToLowerInvariant();
        }
    }

    #endregion

    #region Secure Random Generation

    /// <summary>
    /// Cryptographically secure random number generation.
    /// NEVER use Random class for security-sensitive operations!
    /// </summary>
    public static class SecureRandom
    {
        /// <summary>
        /// Generate random integer in range [min, max).
        /// </summary>
        public static int GetRandomInt(int min, int max)
        {
            return RandomNumberGenerator.GetInt32(min, max);
        }

        /// <summary>
        /// Generate random bytes.
        /// </summary>
        public static byte[] GetRandomBytes(int length)
        {
            return RandomNumberGenerator.GetBytes(length);
        }

        /// <summary>
        /// Generate random string for passwords/tokens.
        /// </summary>
        public static string GetRandomString(int length, string charset = "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789")
        {
            var result = new char[length];
            var charsetLength = charset.Length;

            for (var i = 0; i < length; i++)
            {
                result[i] = charset[RandomNumberGenerator.GetInt32(charsetLength)];
            }

            return new string(result);
        }
    }

    #endregion

    #region Rate Limiting

    /// <summary>
    /// Simple rate limiting to prevent abuse.
    /// Use for: API endpoints, login attempts, password resets.
    /// </summary>
    public class RateLimiter
    {
        private readonly Dictionary<string, List<DateTime>> _requests = new();
        private readonly int _maxRequests;
        private readonly TimeSpan _timeWindow;
        private readonly SemaphoreSlim _lock = new(1, 1);

        public RateLimiter(int maxRequests, TimeSpan timeWindow)
        {
            _maxRequests = maxRequests;
            _timeWindow = timeWindow;
        }

        public async Task<bool> IsAllowedAsync(string identifier)
        {
            await _lock.WaitAsync();
            try
            {
                var now = DateTime.UtcNow;
                var cutoff = now - _timeWindow;

                if (!_requests.TryGetValue(identifier, out var timestamps))
                {
                    timestamps = new List<DateTime>();
                    _requests[identifier] = timestamps;
                }

                // Remove old entries
                timestamps.RemoveAll(t => t < cutoff);

                if (timestamps.Count >= _maxRequests)
                {
                    return false; // Rate limit exceeded
                }

                timestamps.Add(now);
                return true;
            }
            finally
            {
                _lock.Release();
            }
        }
    }

    #endregion

    #region Secure Configuration

    /// <summary>
    /// Secure configuration management.
    /// NEVER hardcode secrets in source code!
    /// </summary>
    public static class SecureConfiguration
    {
        /// <summary>
        /// Load secrets from environment variables or secure store.
        /// For production: Use Azure Key Vault, AWS Secrets Manager, etc.
        /// </summary>
        public static string GetSecret(string key)
        {
            // Check environment variable first
            var value = Environment.GetEnvironmentVariable(key);

            if (string.IsNullOrEmpty(value))
            {
                throw new InvalidOperationException($"Secret '{key}' not found");
            }

            return value;
        }

        /// <summary>
        /// Example: Connection string without exposing password in logs.
        /// </summary>
        public static string GetSecureConnectionString()
        {
            var server = GetSecret("DB_SERVER");
            var database = GetSecret("DB_NAME");
            var userId = GetSecret("DB_USER");
            var password = GetSecret("DB_PASSWORD");

            return $"Server={server};Database={database};User Id={userId};Password={password};Encrypt=true;";
        }
    }

    #endregion
}
