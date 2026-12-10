using System.Security.Cryptography;
using System.Text;

using JJDevHub.Audit;

using Shouldly;

namespace JJDevHub.Audit.Tests
{
    public sealed class ChainTests
    {
        private static readonly Guid LessonId = Guid.Parse("018f1b2c-3d4e-7a89-8b01-23456789abcd");

        [Fact]
        public void Chain_detects_tampered_middle_hash()
        {
            AuditLink[] chain = ChainOf(LessonId, 1);
            AuditLink middle = chain[1] with { Hash = Flip(chain[1].Hash) };

            AuditVerification verification = AuditChain.Verify([chain[0], middle, chain[2]]);

            verification.IsValid.ShouldBeFalse();
            verification.FirstBrokenId.ShouldBe(middle.Id);
        }

        [Fact]
        public void Chain_accepts_linked_entries()
        {
            AuditVerification verification = AuditChain.Verify(ChainOf(LessonId, 1));

            verification.IsValid.ShouldBeTrue();
            verification.FirstBrokenId.ShouldBeNull();
            verification.CheckedCount.ShouldBe(3);
        }

        [Fact]
        public void Chain_detects_removed_middle()
        {
            AuditLink[] chain = ChainOf(LessonId, 1);

            AuditVerification verification = AuditChain.Verify([chain[0], chain[2]]);

            verification.IsValid.ShouldBeFalse();
            verification.FirstBrokenId.ShouldBe(chain[2].Id);
        }

        [Fact]
        public void Chain_isolates_entities()
        {
            AuditLink[] intact = ChainOf(LessonId, 1);
            AuditLink foreign = ChainOf(Guid.Parse("018f1b2c-3d4e-7a89-8b01-23456789abce"), 10)[0];
            AuditLink broken = foreign with { Hash = Flip(foreign.Hash) };
            AuditVerification verification = AuditChain.Verify([intact[0], intact[1], intact[2], broken]);
            verification.IsValid.ShouldBeFalse();
            verification.FirstBrokenId.ShouldBe(broken.Id);
        }

        [Fact]
        public void Hash_matches_canonical_lines()
        {
            DateTimeOffset occurredAt = new DateTimeOffset(2026, 12, 10, 22, 0, 0, TimeSpan.Zero).AddTicks(7);
            string canonical = string.Join(
                '\n',
                "2026-12-10T22:00:00.000000Z",
                "sub-1",
                AuditDocuments.LessonRevisedAction,
                AuditDocuments.LessonType,
                LessonId.ToString("D"),
                "{\"visibility\":\"public\"}",
                "{\"visibility\":\"students\"}",
                "corr-1",
                AuditChain.Genesis);
            string expected = Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(canonical)));

            AuditChain.Canonical(occurredAt, "sub-1", AuditDocuments.LessonRevisedAction, AuditDocuments.LessonType, LessonId, "{\"visibility\":\"public\"}", "{\"visibility\":\"students\"}", "corr-1", AuditChain.Genesis).ShouldBe(canonical);
            AuditChain.Compute(occurredAt, "sub-1", AuditDocuments.LessonRevisedAction, AuditDocuments.LessonType, LessonId, "{\"visibility\":\"public\"}", "{\"visibility\":\"students\"}", "corr-1", AuditChain.Genesis).ShouldBe(expected);
        }

        private static AuditLink[] ChainOf(Guid entityId, long firstId)
        {
            var links = new AuditLink[3];
            string previous = AuditChain.Genesis;
            for (int index = 0; index < links.Length; index++)
            {
                DateTimeOffset occurredAt = new DateTimeOffset(2026, 12, 10, 22, 0, index, TimeSpan.Zero);
                string? before = index == 0 ? null : "{\"n\":" + (index - 1) + "}";
                string after = "{\"n\":" + index + "}";
                links[index] = new AuditLink(
                    firstId + index,
                    AuditChain.Trim(occurredAt),
                    "sub-1",
                    AuditDocuments.LessonRevisedAction,
                    AuditDocuments.LessonType,
                    entityId,
                    before,
                    after,
                    "corr-1",
                    previous,
                    AuditChain.Compute(occurredAt, "sub-1", AuditDocuments.LessonRevisedAction, AuditDocuments.LessonType, entityId, before, after, "corr-1", previous));
                previous = links[index].Hash;
            }

            return links;
        }

        private static string Flip(string hash)
        {
            return hash[0] == '0' ? "1" + hash[1..] : "0" + hash[1..];
        }
    }
}