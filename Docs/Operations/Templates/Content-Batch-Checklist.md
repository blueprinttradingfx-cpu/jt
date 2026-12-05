# Procedural Content Batch Acceptance

Use for any proposed generator/content change. Do not treat a generated witness alone as sufficient; independently validate the represented level.

## Batch identity
- Content batch ID:
- Source SHA:
- Generator version:
- Seed range / deterministic input:
- Configuration:
- Target modes:
- Date:

## Validation evidence
- [ ] Same seed + generator version reproduces the same level representation.
- [ ] Every generated witness obeys translation-only placement rules.
- [ ] Independent solver validates each serialized level.
- [ ] Exact target coverage is verified (not cell-count equality alone).
- [ ] No overlap, out-of-bounds, or non-target placement is accepted.
- [ ] Bounded search/generation returns explicit failure on exhausted limits.
- [ ] Normal, Hard, and Daily isolation rules remain intact.
- [ ] Reward and save behavior are unchanged or migration-tested.
- [ ] Representative early/middle/late difficulty review completed.
- [ ] Negative cases and generation failure UI are tested.

## Batch results
| Metric | Result |
|---|---|
| Candidates generated | |
| Valid witness | |
| Independent solver solved | |
| Inconclusive / bounded failure | |
| Invalid candidates rejected | |
| Duplicate representations | |
| Manual review sample | |

## Decision
- Accepted / rejected:
- Rejected candidate references:
- Regression report:
- Reviewer:
- Notes:
