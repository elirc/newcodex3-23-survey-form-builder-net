# Survey Builder (.NET) Upskill Notes

This is the ASP.NET Core minimal API + React twin of the TypeScript `23-survey-form-builder` ([elirc/newcodex3-23-survey-form-builder](https://github.com/elirc/newcodex3-23-survey-form-builder)). The whole server is [Program.cs](../server/Program.cs) (118 lines). Read it top to bottom once, then use this guide. Nothing here was run with `dotnet`; behaviour that depends on framework defaults is marked **(verify)**.

## What Is Actually Here

- Seed data ([L8-L16](../server/Program.cs#L8-L16)): one form, `form-1`, already `Published = true` at version 1, with `q-name` (required text), `q-rating` (required rating), and `q-followup` (optional text shown when `q-rating <= 3`).
- Storage: `forms` and `responses` are plain `List<T>` ([L8](../server/Program.cs#L8), [L17](../server/Program.cs#L17)) shared by every request.
- CORS allows any origin, header, and method ([L4](../server/Program.cs#L4)).
- No authentication or ownership anywhere: every form and every result is visible to every caller.

## Endpoint Map

| Method + path | Lines | Behavior |
| --- | --- | --- |
| `GET /api/forms` | [L19](../server/Program.cs#L19) | All forms, drafts included |
| `GET /api/forms/{formId}` | [L20](../server/Program.cs#L20) | One form, published or not; 404 if missing |
| `POST /api/forms` | [L22-L27](../server/Program.cs#L22-L27) | Creates `form-{Count+1}`, version 1, unpublished; no validation of questions |
| `POST /api/forms/{formId}/publish` | [L29-L36](../server/Program.cs#L29-L36) | Sets `Published = true` and increments `Version` on every call |
| `POST /api/public/forms/{formId}/responses` | [L38-L49](../server/Program.cs#L38-L49) | Published forms only; required-field validation; stores `SchemaVersion` |
| `GET /api/forms/{formId}/results` | [L51-L60](../server/Program.cs#L51-L60) | Total plus counts grouped by the literal key `"q-rating"` |
| `GET /api/forms/{formId}/responses.csv` | [L62-L74](../server/Program.cs#L62-L74) | Header of question ids, one row per response |

## Trace: Submitting A Response

`POST /api/public/forms/form-1/responses` with `{ "answers": { "q-name": "Ana", "q-rating": "2", "q-followup": "Faster load" } }`:

1. Body binds to `SubmitResponseRequest(Dictionary<string, string> Answers)` ([L117](../server/Program.cs#L117)). Every answer is a **string**; a JSON number such as `"q-rating": 2` is expected to fail binding with a 400, because System.Text.Json does not coerce numbers into `string` by default **(verify)**.
2. [L40](../server/Program.cs#L40) finds the form only if `Published`; otherwise 404.
3. `Validate` ([L78-L89](../server/Program.cs#L78-L89)) loops over questions that are `Required` **and** visible, and reports `"{id} is required."` when the answer is missing or whitespace. That is the whole validation: choice options, rating ranges, unknown keys, and answers to hidden questions are not checked.
4. `IsVisible` ([L91-L101](../server/Program.cs#L91-L101)): no condition means visible; `eq` compares strings with `==`; `lte` parses both sides with `decimal.TryParse` and compares; any other operator returns `false`, so the question is hidden. `decimal.TryParse(string, out decimal)` uses the current culture **(verify)**, so `"2.5"` may not parse on a server whose culture uses a decimal comma.
5. Errors return `400` with a JSON array of strings ([L44](../server/Program.cs#L44)).
6. The response is stored with `form.Version` ([L46](../server/Program.cs#L46)) and the whole `Answers` dictionary, then `201 Created` points at `/api/forms/{formId}/responses/{id}` ([L48](../server/Program.cs#L48)), a route that does not exist.

## Compared With The TypeScript Twin

| Concern | TypeScript twin | This .NET twin |
| --- | --- | --- |
| Storage | Prisma, Postgres `jsonb` columns | In-memory lists, lost on restart |
| Identity | `x-user-id` header with a default owner; owner filter in every owner query | None at all |
| Public lookup | By slug with `status = PUBLISHED` | By id with `Published == true` |
| Status model | `DRAFT` / `PUBLISHED` / `ARCHIVED` enum (`ARCHIVED` unused) | `bool Published` |
| Question model | zod discriminated union with per-type fields | One `Question` record with `Options[]` on every type; `QuestionType` enum |
| Schema validation on create | zod + unique ids + condition targets | None |
| Answer types | string, number, or null | Strings only |
| Operators | `equals`, `notEquals` | `eq`, `lte`; anything else hides the question |
| Answer validation | Required, type, option id, rating range; errors collected per question | Required only; list of messages |
| Schema version on responses | Not stored | `SchemaVersion` stored; publish bumps `Version` |
| Results | Summary for every question from the current schema | Grouped counts for hard-coded `"q-rating"` only; no form-exists check |
| CSV | Every cell quoted, quotes doubled, `submittedAt` and `respondent` columns | Quoted only when a value contains a comma; question-id columns only |
| Invalid input | zod failures become 500 through the shared handler | Binding failures return 400 from the framework **(verify)**; null collections can throw (see Finding 6) |

## Findings Worth Discussing

1. **No authorization anywhere.** Every endpoint except the public submit is meant for owners, but [L19-L74](../server/Program.cs#L19-L74) never asks who the caller is. Anyone can list drafts, publish any form, and download every response as CSV.
2. **Client and server disagree about visibility.** The client hides `q-followup` unless `Number(answers["q-rating"] || 0) <= 3` ([App.tsx L13](../client/src/App.tsx#L13)), so with no rating entered it *shows* the follow-up (0 <= 3). The server's `decimal.TryParse` on a missing answer fails, so it *hides* it. Verified by porting both expressions to JavaScript (Exercise 3).
3. **CSV escaping only handles commas.** `EscapeCsv` ([L103](../server/Program.cs#L103)) quotes a value only when it contains `,`. A value with a double quote or a newline is written raw, which corrupts the row; nothing guards against formula injection (`=`, `+`, `-`, `@` prefixes). Rows end with `AppendLine`, i.e. `Environment.NewLine`: CRLF on Windows, LF on Linux.
4. **Results are hard-wired to one question.** [L55](../server/Program.cs#L55) reads `"q-rating"` for every form, so any form without that id reports empty ratings; a missing `formId` returns `200` with `total: 0` instead of 404.
5. **Publish is not idempotent and nothing can be edited.** Every `POST .../publish` increments `Version` ([L34](../server/Program.cs#L34)), but there is no update endpoint, so versions advance without the schema ever changing. The idea of `SchemaVersion` is right; the trigger is wrong.
6. **Missing collections become exceptions.** Records bind missing constructor parameters to their default **(verify)**, so a body with no `questions` makes `request.Questions.ToList()` ([L24](../server/Program.cs#L24)) throw, and a body with no `answers` makes `Validate` dereference a null dictionary ([L83](../server/Program.cs#L83)). `<Nullable>enable</Nullable>` only produces compile-time warnings; it does not reject nulls at runtime in .NET 8 **(verify)**.
7. **Enum drift with the client.** `QuestionType` is a C# enum ([L118](../server/Program.cs#L118)). Without a `JsonStringEnumConverter`, System.Text.Json writes enums as numbers (`0`, `1`, `2`) **(verify)**, while the client models `type` as `"text" | "choice" | "rating"` ([App.tsx L3](../client/src/App.tsx#L3)). Once the client starts calling the API, those will not line up.
8. **Unsafe shared state.** `List<T>` is not thread-safe, ids come from `Count + 1` ([L24](../server/Program.cs#L24), [L46](../server/Program.cs#L46)), and `FormDefinition` is a mutable class whose `Published` and `Version` are set in place ([L33-L34](../server/Program.cs#L33-L34)). Two concurrent submissions can receive the same id.
9. **Conditions are never validated.** A condition pointing at a nonexistent question makes `GetValueOrDefault` return `null`, so `eq` and `lte` both evaluate to `false` and the question is permanently hidden; if it is required, the requirement silently disappears.

## Exercises

Each exercise has a **Check** you can run against the code as it is, with plain Node or `grep`; no `dotnet` needed.

1. **Count the endpoints.** Goal: confirm the endpoint map.
   **Check:** `grep -c "app.Map" server/Program.cs` prints `7`.

2. **Find the authorization.** Goal: prove there is none.
   **Check:** `grep -n -i -E "authoriz|authent|ownerid|x-user" server/Program.cs` prints nothing.

3. **Reproduce the visibility split (Finding 2).** Goal: port `IsVisible` and the client filter to JavaScript and compare them.
   ```js
   import test from "node:test";
   import assert from "node:assert/strict";
   const tryDec = (s) => (s != null && /^\s*[+-]?\d+(\.\d+)?\s*$/.test(s)) ? Number(s) : null; // invariant-culture approximation
   function isVisible(q, answers) {                                   // Program.cs L91-L101
     if (!q.condition) return true;
     const actual = answers[q.condition.questionId];
     if (q.condition.operator === "eq") return actual === q.condition.value;
     if (q.condition.operator === "lte") { const l = tryDec(actual), r = tryDec(q.condition.value); return l !== null && r !== null && l <= r; }
     return false;
   }
   const clientVisible = (q, a) => !q.condition || Number(a[q.condition.questionId] || 0) <= Number(q.condition.value); // App.tsx L13
   const followup = { condition: { questionId: "q-rating", operator: "lte", value: "3" } };
   test("agree when answered", () => { for (const r of ["1", "3", "4", "5"]) assert.equal(isVisible(followup, { "q-rating": r }), clientVisible(followup, { "q-rating": r })); });
   test("disagree when empty", () => { assert.equal(isVisible(followup, {}), false); assert.equal(clientVisible(followup, {}), true); });
   ```
   **Check:** `node --test` on that file reports `# pass 2`.

4. **Break the CSV (Finding 3).** Goal: port `EscapeCsv` as `` const escapeCsv = (v) => v.includes(",") ? `"${v.replaceAll('"', '""')}"` : v; ``.
   **Check:** `escapeCsv('say "hi"')` returns the input unchanged and `escapeCsv("a\nb")` still contains a raw newline. Then write a fixed version that quotes when the value contains `,`, `"`, `\r`, or `\n`, and assert `fixed('say "hi"') === '"say ""hi"""'`.

5. **Unknown operators.** Goal: predict what `"operator": "gte"` does.
   **Check:** with the port from Exercise 3, `isVisible({ condition: { questionId: "a", operator: "gte", value: "1" } }, { a: "5" })` is `false`. Explain why a required question with that condition can never produce a "required" error.

6. **Fix the results endpoint on paper.** Goal: rewrite [L51-L60](../server/Program.cs#L51-L60) to return 404 for unknown forms and a summary for every `Rating` question.
   **Check:** your version looks up the form first (`Results.NotFound()` path present), iterates `form.Questions.Where(q => q.Type == QuestionType.Rating)`, and contains no string literal `"q-rating"`.

7. **Validate on submit like the TS twin.** Goal: list the checks to add to `Validate` so it matches [validate.ts](https://github.com/elirc/newcodex3-23-survey-form-builder/blob/main/server/src/responses/validate.ts).
   **Check:** your list covers option membership for `Choice`, a numeric range for `Rating` (the record has no `Min`/`Max`, so you must add them or hard-code 1 to 5 and say which), and collecting errors per question id rather than as a flat list.

8. **Design versioned publishing.** Goal: make `SchemaVersion` meaningful.
   **Check:** your design adds an update endpoint that only edits drafts, bumps `Version` only when a draft with changes is published, and keeps old versions so `responses.csv` can render each response against the questions it was answered with.

## Interview Prompts Grounded In This Code

- Why store `SchemaVersion` on a response ([L115](../server/Program.cs#L115)), and why does bumping it on every publish call ([L34](../server/Program.cs#L34)) defeat the purpose?
- The client and server both evaluate conditions. How would you guarantee they agree (shared rule definitions, server-rendered visibility, or a contract test)? Use Finding 2 as the example.
- What does `Dictionary<string, string>` for answers cost you compared with the TS twin's `string | number | null`?
- Where would ownership checks go in a minimal API: endpoint filters, `RequireAuthorization` policies, or inside each handler?

## Verification Notes

Refined on 2026-10-06. Line references were read from the source. Findings 2 and 3 and Exercises 3 to 5 were checked by porting `IsVisible`, the client filter, and `EscapeCsv` to JavaScript and running them with `node --test` (4 tests passing; `decimal.TryParse` was approximated with invariant-culture parsing). Exercise 1 and 2 greps were run. `dotnet` was not run, so every **(verify)** item describes expected framework behaviour, not observed output.
