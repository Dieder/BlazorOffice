---
name: function-reliability-review
description: Review Azure Functions for duplicate delivery, retries, partial failures, concurrency, and message settlement. Use when implementing or reviewing queue, Service Bus, or event-triggered functions.
---

# Function reliability review

## Goal
Identify concrete failure scenarios and recommend the smallest
appropriate reliability improvements.

## Procedure
1. Identify the trigger, worker model, and binding extension.
2. Inspect retry, concurrency, and settlement configuration.
3. Trace processing from receipt to all externally visible effects.
4. Check behavior when:
   - The same event is delivered twice.
   - Two instances process the same business operation concurrently.
   - Processing fails after a database write.
   - Publishing a follow-up message fails.
   - Cancellation or a message-lock expiry occurs.
5. Check poison-message or dead-letter handling.
6. Recommend tests for confirmed risks.

## Rules
- Do not assume exactly-once delivery.
- Do not assume all triggers support the same retry mechanism.
- Do not recommend an outbox without explaining the consistency requirement.
- Distinguish confirmed problems from questions requiring more context.
- Review first; do not edit files unless requested.

## Output
For each finding, provide:
- Severity.
- File and relevant location.
- Failure scenario.
- Existing safeguards.
- Recommended correction.
- Suggested regression test.

If no issues are found, report the scope reviewed and remaining limitations.
