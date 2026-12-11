using JJDevHub.Shared.Kernel;

namespace JJDevHub.EventStore
{
    internal static class StreamGuard
    {
        public static Result? Reject(StreamKey streamId, IReadOnlyList<NewEvent>? events)
        {
            Result? key = RejectKey(streamId);
            if (key is Result failure)
            {
                return failure;
            }

            if (events is null)
            {
                throw new ArgumentNullException(nameof(events));
            }

            if (events.Count == 0)
            {
                return Result.Fail(ResultErrorKind.Invalid, "stream.events.empty");
            }

            for (int index = 0; index < events.Count; index++)
            {
                if (events[index] is null)
                {
                    throw new ArgumentNullException(nameof(events));
                }
            }

            return null;
        }

        public static Result? RejectKey(StreamKey streamId)
        {
            if (string.IsNullOrWhiteSpace(streamId.Value))
            {
                return Result.Fail(ResultErrorKind.Invalid, "stream.key.blank");
            }

            return null;
        }

        public static Result VersionConflict()
        {
            return Result.Fail(ResultErrorKind.Conflict, "stream.version.conflict");
        }

        public static int VersionFor(int expectedVersion, int index)
        {
            return expectedVersion + index + 1;
        }
    }
}