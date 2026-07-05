using System.Security.Cryptography;
using System.Text;

namespace backend_dotnet.Services
{
    public class HashService
    {
        public string ComputeHash(byte[] fileBytes)
        {
            using (SHA256 sha256 = SHA256.Create())
            {
                byte[] hashBytes = sha256.ComputeHash(fileBytes);
                return Convert.ToHexString(hashBytes);
            }
        }
    }
}