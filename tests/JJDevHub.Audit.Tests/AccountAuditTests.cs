using System.Text.Json;

using JJDevHub.Audit;

using Shouldly;

namespace JJDevHub.Audit.Tests
{
    public sealed class AccountAuditTests
    {
        [Fact]
        public void Account_audit_json_has_no_password_hash()
        {
            string json = AuditDocuments.AccountCreated("owner@example.com", "owner");

            using JsonDocument document = JsonDocument.Parse(json);
            string[] names = document.RootElement.EnumerateObject().Select(property => property.Name).ToArray();

            json.ShouldBe("{\"email\":\"owner@example.com\",\"role\":\"owner\"}");
            names.ShouldBe(["email", "role"]);
        }
    }
}