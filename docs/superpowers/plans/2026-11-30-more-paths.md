# More learning paths Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax.

**Goal:** Add seven learning paths covering design patterns, payments, mobile, search, observability, and messaging with APIs.

**Architecture:** Plain data in `src/data/paths.ts`, with a new `p(slug)` step helper. The Paths page and `check:content` already fail the build on an unknown slug or a broken reading-time promise.

**Tech Stack:** Astro 5, TypeScript.

**Spec:** `docs/superpowers/specs/2026-11-30-more-paths-design.md`

## Global Constraints
- Every step slug must exist as a concept, pattern or study.
- Changelog dates strictly newest-first and distinct (newest is 2026-12-07).
- Caveman style applies to chat only; site copy is normal English.

## Review Focus
- A path step that appears twice in one path: the page would show it twice.
- A pattern step rendered with the wrong link folder: the page maps `kind: 'pattern'` to `/patterns/`.
- A path that is too long to finish: keep each to 8 to 12 steps.

---

### Task 1: Pattern helper and the two pattern paths
**Files:** Modify `src/data/paths.ts`
**Interfaces:** Produces `const p = (slug: string): PathStep` (kind `'pattern'`).
- [ ] Add `p` beside `c` and `s`.
- [ ] Add path `patterns-every-developer-meets` (audience "Start here"): `day('Creational', p('factory-method'), p('builder'), p('singleton'))`, `day('Structural', p('adapter'), p('decorator'), p('facade'), p('proxy'))`, `day('Behavioral', p('strategy'), p('observer'), p('command'), p('state'), p('template-method'))`.
- [ ] Add path `patterns-for-services-and-concurrency`: repository, unit-of-work, data-mapper, anti-corruption-layer, backends-for-frontends, sidecar, ambassador, scatter-gather, claim-check, future-promise, reactor, read-write-lock (all `p`).
- [ ] Run `npm run build`; expected: completes, `/paths/` lists both.

### Task 2: Payments, mobile and search paths
**Files:** Modify `src/data/paths.ts`
- [ ] `moving-money-safely`: c money-representation-and-rounding, double-entry-bookkeeping, card-payment-lifecycle, tokenization-and-pci-scope, reconciliation-and-settlement; s double-entry-ledger, payment-system, stripe-api-rate-limiters-and-idempotency, payment-reconciliation-service, payment-disputes-and-chargebacks.
- [ ] `apps-on-bad-networks`: c unreliable-mobile-networks, local-first-and-optimistic-ui, sync-queues-and-conflict-resolution, push-notifications-delivery, old-app-versions-and-api-compatibility; s offline-first-sync-engine, notification-system, mobile-backend-for-frontend, mobile-release-and-rollout-system.
- [ ] `how-search-works`: c inverted-indexes-and-text-search, bm25-and-relevance-ranking, segments-and-near-real-time-indexing, distributed-search-scatter-gather, autocomplete-and-typeahead, search-quality-evaluation; s search-autocomplete, search-engine, search-relevance-pipeline.
- [ ] Run `npm run build`; expected: completes.

### Task 3: Observability and messaging-with-APIs paths
**Files:** Modify `src/data/paths.ts`
- [ ] `seeing-inside-a-running-system`: c structured-logging, metrics, cardinality-and-sampling, distributed-tracing, red-use-and-golden-signals, slos-and-error-budgets, alerting, health-checks, synthetic-monitoring-and-rum, profiling-and-flame-graphs; s metrics-monitoring, distributed-tracing-system.
- [ ] `messaging-and-apis-between-services`: c api-styles, pagination, optimistic-concurrency-and-etags, api-versioning, schema-evolution-and-compatibility, async-apis-and-long-running-operations, webhooks, message-queues, delivery-guarantees, ordering-and-partitioning, dead-letter-queues-and-poison-messages, transactional-outbox.
- [ ] Run `npm run build`.

### Task 4: Surface, changelog, verify, commit
**Files:** Modify `src/data/changelog.ts`, `README.md` (only if it states a path count), `PLAN.md` (only if it states one)
- [ ] Add changelog entry dated `2026-12-08`, title "Seven new learning paths", linking `paths/`.
- [ ] Update any stated path count (grep `paths` in README and PLAN).
- [ ] Run `npm test`, `npm run check:content`, `npm run check:types`, `npm run build`, `node scripts/smoke-pages.mjs --only /paths`; all clean.
- [ ] Commit.
