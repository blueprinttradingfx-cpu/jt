# Operational Metrics Dictionary

This is an internal measurement specification, not authorization to collect telemetry. Use manual test evidence and voluntary reports until a provider and data flow are explicitly approved.

## Measurement rules
- Define the population, event, time window, denominator, exclusions, and source before comparing values.
- Segment only when the segment is necessary to answer the question; prefer mode and coarse level bands.
- Do not compare cohorts with different app versions, onboarding, content, or collection rules without labeling the difference.
- Report sample size and missingness alongside every rate.
- Suppress or combine very small groups to reduce re-identification risk.
- Do not set numerical targets until a representative baseline and product tolerance are approved.

## Definitions
| Metric | Definition | Denominator / caveat |
|---|---|---|
| Crash-free sessions | Sessions with no app process crash divided by sessions observed | Requires a reviewed crash/session source; not currently collected |
| Startup success | Successful entry to the first usable screen divided by launch attempts | Define timeout and process-kill handling before measuring |
| Level completion rate | Completed level attempts divided by started level attempts | Use same mode, level band, version, and observation window |
| Level abandonment | Started attempts with no completion within a defined inactivity window | The inactivity window must be approved; backgrounding is not automatically abandonment |
| Retry rate | Additional attempts on the same level divided by initial attempts | Distinguish intentional restart from crash/relaunch |
| Hint usage rate | Attempts with at least one Hint activation divided by completed/started attempts | Report the denominator explicitly; inventory purchases are not Hint activation |
| Hard completion rate | Hard sessions completed divided by Hard sessions started | Small milestone samples can be misleading |
| Daily participation | Unique local Daily Challenge entries in a defined cohort | Without approved identity, do not claim unique people across devices |
| Save recovery incidence | Observed backup recoveries divided by app starts where save status is available | Requires local diagnostic review; do not upload raw profile data |
| Generation failure rate | Explicit generation failures divided by generation attempts | Keep solver inconclusive distinct from invalid level |
| Performance p95 | 95th percentile of a named timing measure | State device, build, sample count, and measurement method |
| Support issue rate | Reports in a category divided by active installs or sessions only if a trustworthy denominator exists | Otherwise report counts and themes, not a fabricated rate |

## Guardrail metrics
- Save corruption / unrecoverable profile count.
- Reward duplication or progression rollback reports.
- Startup and level-generation hard failures.
- Crash/ANR severity when reliable reviewed diagnostics are available.
- Support reports indicating privacy, safety, or payment confusion.

## Interpretation
A movement in a metric is not automatically a product defect or improvement. Check sample size, build/version mix, device mix, reporting bias, and simultaneous changes. Never optimize session length or hint spending at the expense of puzzle fairness, accessibility, or save integrity.
