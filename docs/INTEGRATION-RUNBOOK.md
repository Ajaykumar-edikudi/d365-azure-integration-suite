# Integration Operations Runbook

## Message Processing

- Validate required envelope fields before processing payload data.
- Verify source, event type, entity type, and payload version.
- Check idempotency state before external updates.
- Use a bounded retry policy for transient dependencies.
- Record correlation and message IDs with every trace.
- Move unrecoverable messages to the dead-letter queue.

## Dataverse Integration

- Use application users with least-privilege access.
- Query only required columns and use bounded result sets.
- Respect alternate-key and optimistic concurrency requirements.
- Replay failed messages without duplicating downstream transactions.
- Reconcile source and target totals after a batch recovery.

## Incident Checklist

1. Identify the correlation and source message IDs.
2. Check API Management and Application Insights traces.
3. Determine whether the failure occurred during validation or update.
4. Inspect Service Bus retry and dead-letter state.
5. Correct configuration or dependency availability.
6. Replay only messages proven safe for reprocessing.
7. Reconcile the affected records and document the incident.

## Security Checklist

- Rotate application credentials before expiration.
- Use Key Vault references instead of source-controlled secrets.
- Restrict Service Bus and Function permissions by resource.
- Remove unnecessary API Management subscription access.
- Audit administrative changes and application role assignments.
