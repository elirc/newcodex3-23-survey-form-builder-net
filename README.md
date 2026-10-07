# 23. Survey/Form Builder (.NET + React)

ASP.NET Core minimal API and React TypeScript twin of the Typeform-lite builder in [elirc/newcodex3-23-survey-form-builder](https://github.com/elirc/newcodex3-23-survey-form-builder): forms made of text, choice, and rating questions, a publish step, public response collection with conditional visibility, a results endpoint, and CSV export.

## What is actually inside

- **One server file.** [server/Program.cs](server/Program.cs) (118 lines) holds seven endpoints, the validation and visibility helpers, and the model types. Storage is two in-memory `List<T>` collections seeded with one published form; data is lost on restart.
- **No packages.** [SurveyBuilder.Api.csproj](server/SurveyBuilder.Api.csproj) targets `net8.0` with the Web SDK and nothing else: no EF Core, no database, no authentication.
- **Validation is required-field only.** Conditions support `eq` and `lte`; choice options and rating ranges are not checked on submit.
- **Responses record the schema version** they were submitted against (`FormResponse.SchemaVersion`), and publishing bumps the form's version.
- **The React client is a static preview.** [client/src/App.tsx](client/src/App.tsx) evaluates the one `lte` condition locally and shows hard-coded dashboard numbers; it never calls the API.

## Running it

Not run for this guide. With the .NET 8 SDK, `dotnet run --project server` should start the API. The client is a standalone Vite package (`npm install` then `npm run dev` inside `client/`, dependencies pinned to `latest`), but its `tsconfig.json` extends `../../../tsconfig.base.json`, which exists only in the parent monorepo [elirc/newcodex3](https://github.com/elirc/newcodex3), so `npm run build` (`tsc -b`) is expected to fail in this standalone copy.

## Production direction (not implemented here)

- Store form definitions as JSONB with a version number, and validate responses against the published version.
- Keep response collection public but scoped by unguessable public form ids, with rate limits.
- Use JSONB queries or projection tables for dashboards and CSV generation.

The guide in [docs/upskill.md](docs/upskill.md) walks every endpoint with line references, lists verified defects, compares this twin with the TypeScript one, and gives exercises with Checks you can run without `dotnet`.
