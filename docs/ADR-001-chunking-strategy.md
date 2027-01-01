# ADR-001: Chunking strategy for accident reports

- **Status:** Accepted
- **Date:** 2027-01-01
- **Data:** 200 synthetic accident reports, English with some Hindi and Hinglish

## Context

The assistant answers questions about accident reports using hybrid search (vector + keyword) on Azure AI Search.
Every report PDF has the same six headings: Accident Summary, Vehicles, Parties and Statements, Police Report, Policy, Claims.
We need chunks that are small enough to match a question precisely, but complete enough for the model to answer correctly.

## Options considered

| Option | For | Against |
|---|---|---|
| Fixed-size chunks | Works for any document | Can cut a statement or fact in half; not tested here |
| One chunk per report | Nothing is split apart | One vector for six topics dilutes each of them; not tested here |
| One chunk per section | One topic per chunk; follows the report's own structure | Related facts can land in different chunks |

## Decision

We create one chunk per report section, so six chunks per report. Each chunk covers one topic, so its vector stays close to questions about that topic. One vector for a whole report would mix six topics and dilute each of them.

Every chunk must make sense alone, so it starts with the report number, section, city and accident date. The Parties and Statements chunk also repeats each vehicle's make, model and type, because the original text gives only the number plate.

Search returns up to 5 reports with the best 2 chunks each.

## Evidence

Test set: 10 questions in `docs/rag-test-questions.json`. Recall is the average of the 7 questions that have an expected report.

| Change | Result |
|---|---|
| Ignore common words such as "accident" in keyword search | Q04 recall 0.50 to 0.75; average 0.93 to 0.96 |
| Match vehicle plates with or without spaces | Q02 without filters: not in the top 5, then 1st of 200 |
| 3 chunks per report instead of 2 | No improvement: the third chunk was Police Report, not Vehicles. Reverted |
| Add make, model and type after each plate in the Parties chunk | Q05 now names the right rider; average recall unchanged at 0.96 |

Answers grounded and cited in `/chat`: 9 of 10, one run each. Q01 fails. Q04 is correct but lists only 1 of 4 matching reports; it listed 3 before the prompt and chunk changes.

## Consequences

**Good**

- Re-ingesting is safe. Chunk IDs are fixed (report number + section, no GUID or timestamp), so an upsert replaces old chunks instead of adding duplicates.
- A report with a missing heading fails loudly instead of being indexed with a part missing.

**Bad**

- The chunker depends on the six headings. A report with a different layout is not indexed until the chunker supports it. If an older version is already indexed, that old version stays.
- Any change to the chunking means re-ingesting every report.
- Vehicle details are stored in two chunks. This uses more tokens, and both must be updated together. Re-ingesting the whole report does that.
- Related facts can still be split between chunks, and recall does not show it, because recall counts reports, not chunks.

**Known gaps**

- A fact written only in Hindi can be missed (AR-260730-001). Hinglish questions work when the agent translates them to English.
- Q01 still counts a car and pedestrian accident as a car and bike accident.
