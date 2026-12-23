# ADR-0004: Data store – Azure Table Storage

Status: Proposed · Date: 2026-12-16

## Context

User asked for "the cheapest possible data storage solution", Aspire for local + deployment, and we already need a storage account for files. Data is small (hundreds to low thousands of entities), mostly key/partition-based reads, few concurrent writers, one region, production only.

Access patterns per feature:

| Feature | Pattern | Fits key/partition store? |
|---------|---------|---------------------------|
| Pages | get by slug, list all (tens) | ✅ |
| Media | list albums, list items per album | ✅ |
| Tilsynsvakt | shifts by date range in a season; guards list; swaps list | ✅ (proven in tilsynsvakt) |
| Flaskeinnsamling | whole season document; per-rode/per-slot updates | ✅ (proven in flaskeinnsamling) |
| Spond index | events by month range; upsert by event id | ✅ |
| Search ("indexing") | free-text across events/pages | ❌ but dataset is tiny → filter in API memory; Azure AI Search Free tier if ever needed |

## Decision

Use **Azure Table Storage** in the same Standard LRS storage account as Blob storage. Local dev uses the **Azurite** emulator via Aspire (`AddAzureStorage(...).RunAsEmulator()` + `AddTables`). Partition design in [architecture.md §5.1](../architecture.md#51-tables-proposed-partitioning).

## Alternatives (verified 2026-12-16 unless marked)

| Option | Cost | Local emulator in Aspire | Fit | Verdict |
|--------|------|--------------------------|-----|---------|
| **Azure Table Storage** | Pay per GB stored + per 10k transactions – for our volume a few NOK/month (⚠️ exact prices not verified; check calculator). No minimum charge. Same account as blobs → no extra resource | ✅ Azurite (one container for Tables + Blobs) | Good: key/partition access, schemaless, ETag concurrency. No joins, no secondary indexes, 64 KiB/property, 1 MiB/entity | **Chosen** – cheapest, simplest, already used by both sibling apps (zero-effort data migration) |
| Cosmos DB free tier | First 1000 RU/s + 25 GB free for the account's lifetime; **one free-tier account per subscription**; not available for serverless | ✅ Cosmos emulator (heavier container; Linux emulator has limitations ⚠️) | Great query model (SQL-like, indexes) | Rejected: free tier may already be used in the subscription, provisioned 1000 RU/s overage is expensive if exceeded, an extra resource, heavier emulator |
| Azure SQL Database free tier | 100,000 vCore-seconds + 32 GB per database per month free, up to 10 DBs per subscription; no SLA; pauses at limit (or bills overage) | ✅ SQL Server container | Relational, best for ad-hoc queries/reporting | Rejected: the free tier's serverless database **auto-pauses** and resumes with a delay on the first query – Leif: "Delay is not ok"; disabling auto-pause leaves the free offer (⚠️ billing not re-verified). Plus EF Core schema migrations and a monthly vCore cap; overkill for our data |
| SQLite on Azure Files in ACA | Pennies | n/a | File locking over SMB is unreliable for SQLite; single writer | Rejected: risky |
| JSON blobs only | Cheapest | ✅ Azurite | No concurrency per item, whole-document rewrites | Partially used: page HTML bodies live in blobs |

## Consequences

- Reconsidered 2026-12-16 after the API became always-on (`minReplicas 1`, ADR-0006): this strengthens the choice – Table Storage has no cold start or pause of its own, whereas Azure SQL serverless would add the resume delay Leif ruled out. No change. (The API scales to zero during development only, ADR-0006.)
- Each store must be designed around its queries (partition per season/month). Contract tests run against Azurite to catch emulator/real differences early.
- If reporting/ad-hoc queries become important, move that feature to Azure SQL free tier – stores are behind interfaces, so the change is local to one feature.
- Backups: enable soft delete on blobs; Table Storage has no point-in-time restore → admin JSON export + periodic export job.
