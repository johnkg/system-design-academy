# More learning paths: design

## Intent and why
Learners find pages through paths. A coverage check on 2026-11-30 showed that none of the 40 design patterns and none of the payments (5), mobile (5) and search (6) concepts appear in any of the 25 paths, and observability (2 of 10), messaging (2 of 9) and API design (3 of 10) are mostly absent. Goal: give each of those areas a guided route.

## Goals
- Add 7 paths to `src/data/paths.ts`: design patterns every developer meets; patterns for services and concurrency; moving money safely; apps on bad networks; how search works; seeing inside a running system; messaging and APIs between services.
- Each path has 8 to 12 steps ordered so later steps lean on earlier ones, a blurb and an audience tag.
- Add a `p(slug)` helper so a path can include patterns (the step type already allows `kind: 'pattern'`).
- Mention the new paths in the changelog and the README path count if it is stated.

## Non-goals
- No new content pages, no change to the Paths page layout.
- No attempt to put every page in a path; paths stay short.

## Anti-goals
- A path that lists pages in an order that makes a step depend on one that comes later.
- A path that breaks the build (the Paths page throws on an unknown slug or an exceeded `maxMinutes`).

## Constraints
- Every step slug must exist; the build checks it.
- Newest-first distinct dates in the changelog; `check:content` enforces PLAN.md counts.

## Approaches
1. Plain data additions in `paths.ts` with a `p()` helper (picked). Smallest change, uses the existing build-time checks.
2. Generate paths from area tags. Rejected: order matters, and a generated order would not teach well.
3. Add a path-editor tool. Rejected: seven static paths do not need it.

## Left to the builder
The exact steps and order of each path (choose from the area's concepts and the related patterns and studies), the blurbs, and whether any path deserves a `maxMinutes` promise.
