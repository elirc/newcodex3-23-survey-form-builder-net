# Survey Builder Upskill Notes

## Core patterns

- Version form schemas so submitted responses always point at the schema they used.
- Store dynamic schemas in JSONB, but validate them before publishing.
- Evaluate conditional visibility both client-side and server-side.
- Aggregate dashboard metrics through JSONB queries or projected analytics tables.
- Generate CSV from a stable question ordering.

## Production checklist

- Published forms are immutable by version.
- Public response endpoints have spam and rate controls.
- Required questions only count when visible.
- CSV exports escape commas and quotes correctly.
- Dashboards ignore draft schema changes.

## Interview prompts

- Why do responses need a schema version?
- How would you model conditional logic without hardcoding question IDs?
- What validation belongs in the builder versus submit endpoint?
- When would you denormalize response analytics?
