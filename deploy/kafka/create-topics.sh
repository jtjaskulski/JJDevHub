#!/bin/bash
set -euo pipefail

bootstrap="${1:-${BOOTSTRAP_SERVER:-kafka:9092}}"
topics=/opt/kafka/bin/kafka-topics.sh
probe=/opt/kafka/bin/kafka-broker-api-versions.sh
attempt=0

until "$probe" --bootstrap-server "$bootstrap" >/dev/null 2>&1; do
  attempt=$((attempt + 1))
  if [[ "$attempt" -ge 45 ]]; then
    echo "broker nie odpowiada: ${bootstrap}" >&2
    exit 1
  fi
  sleep 2
done

"$topics" --bootstrap-server "$bootstrap" --create --if-not-exists --topic learning.catalog --partitions 3 --replication-factor 1
"$topics" --bootstrap-server "$bootstrap" --create --if-not-exists --topic learning.integration --partitions 3 --replication-factor 1 --config cleanup.policy=compact
"$topics" --bootstrap-server "$bootstrap" --create --if-not-exists --topic news.articles --partitions 1 --replication-factor 1
"$topics" --bootstrap-server "$bootstrap" --create --if-not-exists --topic news.articles.dlq --partitions 1 --replication-factor 1
"$topics" --bootstrap-server "$bootstrap" --create --if-not-exists --topic identity.registration --partitions 1 --replication-factor 1
"$topics" --bootstrap-server "$bootstrap" --create --if-not-exists --topic learning.enrollment --partitions 3 --replication-factor 1
enrollment_described=$("$topics" --bootstrap-server "$bootstrap" --describe --topic learning.enrollment)
enrollment_count=$(printf '%s\n' "$enrollment_described" | sed -n 's/.*PartitionCount: \([0-9][0-9]*\).*/\1/p' | head -n 1)
if [[ -n "${enrollment_count}" && "${enrollment_count}" -lt 3 ]]; then
  "$topics" --bootstrap-server "$bootstrap" --alter --topic learning.enrollment --partitions 3
fi
"$topics" --bootstrap-server "$bootstrap" --create --if-not-exists --topic cv.sections --partitions 3 --replication-factor 1
cv_described=$("$topics" --bootstrap-server "$bootstrap" --describe --topic cv.sections)
cv_count=$(printf '%s\n' "$cv_described" | sed -n 's/.*PartitionCount: \([0-9][0-9]*\).*/\1/p' | head -n 1)
if [[ -n "${cv_count}" && "${cv_count}" -lt 3 ]]; then
  "$topics" --bootstrap-server "$bootstrap" --alter --topic cv.sections --partitions 3
fi
"$topics" --bootstrap-server "$bootstrap" --create --if-not-exists --topic contact.integration --partitions 1 --replication-factor 1
"$topics" --bootstrap-server "$bootstrap" --create --if-not-exists --topic audit.events --partitions 1 --replication-factor 1
"$topics" --bootstrap-server "$bootstrap" --create --if-not-exists --topic learning.catalog.dlq --partitions 1 --replication-factor 1
