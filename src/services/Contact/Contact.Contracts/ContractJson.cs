using System.Text.Json;
using System.Text.Json.Serialization.Metadata;

namespace Contact.Contracts
{
    public static class ContractJson
    {
        public static string Serialize(object? value)
        {
            if (value is null)
            {
                throw new InvalidOperationException("Brak faktu kontaktu.");
            }

            JsonTypeInfo? info = Resolve(value.GetType());
            if (info is null)
            {
                throw new InvalidOperationException($"Type {value.GetType().Name} is not in ContractJsonContext.");
            }

            return JsonSerializer.Serialize(value, info);
        }

        private static JsonTypeInfo? Resolve(Type type)
        {
            if (type == typeof(StudentInquiryReceivedV1))
            {
                return ContractJsonContext.Default.StudentInquiryReceivedV1;
            }

            if (type == typeof(RecruiterInquiryReceivedV1))
            {
                return ContractJsonContext.Default.RecruiterInquiryReceivedV1;
            }

            return null;
        }
    }
}