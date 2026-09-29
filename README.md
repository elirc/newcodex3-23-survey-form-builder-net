# 23. Survey/Form Builder (.NET + React)

ASP.NET Core and React TypeScript clone for a Typeform-lite builder with dynamic schemas, public response collection, conditional logic, dashboards, and CSV export.

## What is inside

- Minimal API storing form schemas as JSON-like records, validating responses, aggregating results, and exporting CSV.
- React builder preview with question types, conditional visibility, and response summary.
- Docs covering JSONB schema modeling, conditional engines, and analytics queries.

## Production architecture

- Store form definitions in JSONB with a version number.
- Validate response payloads against the published schema version.
- Keep response collection public but scoped by signed public form IDs.
- Use JSONB queries for dashboards and CSV generation.
