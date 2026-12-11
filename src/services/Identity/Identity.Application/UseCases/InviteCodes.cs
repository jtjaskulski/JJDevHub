using System.Buffers.Text;
using System.Security.Cryptography;

namespace Identity.Application.UseCases
{
    public static class InviteCodes
    {
        public static string Create()
        {
            Span<byte> bytes = stackalloc byte[32];
            RandomNumberGenerator.Fill(bytes);
            return Base64Url.EncodeToString(bytes);
        }
    }
}