using System.Security.Cryptography;

using Contact.Infrastructure.Push;

using Shouldly;

namespace Contact.Push.Tests
{
    public sealed class ServiceAccountTests
    {
        [Fact]
        public void Missing_account_fails_startup()
        {
            InvalidOperationException exception = Should.Throw<InvalidOperationException>(() => PushStartup.RequireAccount(true, "  "));

            exception.Message.ShouldBe("Brak FCM_SERVICE_ACCOUNT_JSON.");
        }

        [Fact]
        public void Disabled_push_does_not_need_an_account()
        {
            PushStartup.RequireAccount(false, null).ShouldBeNull();
        }

        [Fact]
        public void Broken_account_does_not_echo_the_secret()
        {
            using RSA rsa = RSA.Create(2048);
            string json = FcmPayloadTests.AccountJson(rsa.ExportPkcs8PrivateKeyPem(), "http://canary.example/token");

            InvalidOperationException exception = Should.Throw<InvalidOperationException>(() => ServiceAccount.Parse(json));

            exception.Message.ShouldBe(PushStartup.MissingAccount);
            exception.ToString().ShouldNotContain("canary.example");
            exception.ToString().ShouldNotContain("PRIVATE KEY");
        }

        [Fact]
        public void Account_path_loads()
        {
            using RSA rsa = RSA.Create(2048);
            string json = FcmPayloadTests.AccountJson(rsa.ExportPkcs8PrivateKeyPem(), "https://oauth2.googleapis.com/token");
            string path = Path.Combine(Path.GetTempPath(), "jjdevhub-fcm-" + Guid.NewGuid().ToString("N") + ".json");
            try
            {
                File.WriteAllText(path, json);

                ServiceAccount account = ServiceAccount.Parse(path);

                account.ProjectId.ShouldBe("jjdevhub");
                account.ToString().ShouldBe("ServiceAccount");
                account.ToString().ShouldNotContain("PRIVATE KEY");
            }
            finally
            {
                if (File.Exists(path))
                {
                    File.Delete(path);
                }
            }
        }
    }
}