using System.Text;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddCors(options => options.AddDefaultPolicy(policy => policy.AllowAnyHeader().AllowAnyMethod().AllowAnyOrigin()));
var app = builder.Build();
app.UseCors();

var forms = new List<FormDefinition>
{
    new("form-1", "Product Feedback", 1, new List<Question>
    {
        new("q-name", "What is your name?", QuestionType.Text, Array.Empty<string>(), null, true),
        new("q-rating", "How was the experience?", QuestionType.Rating, Array.Empty<string>(), null, true),
        new("q-followup", "What should we improve?", QuestionType.Text, Array.Empty<string>(), new Condition("q-rating", "lte", "3"), false)
    }, true)
};
var responses = new List<FormResponse>();

app.MapGet("/api/forms", () => Results.Ok(forms));
app.MapGet("/api/forms/{formId}", (string formId) => forms.FirstOrDefault(form => form.Id == formId) is { } form ? Results.Ok(form) : Results.NotFound());

app.MapPost("/api/forms", (SaveFormRequest request) =>
{
    var form = new FormDefinition($"form-{forms.Count + 1}", request.Title, 1, request.Questions.ToList(), false);
    forms.Add(form);
    return Results.Created($"/api/forms/{form.Id}", form);
});

app.MapPost("/api/forms/{formId}/publish", (string formId) =>
{
    var form = forms.FirstOrDefault(item => item.Id == formId);
    if (form is null) return Results.NotFound();
    form.Published = true;
    form.Version += 1;
    return Results.Ok(form);
});

app.MapPost("/api/public/forms/{formId}/responses", (string formId, SubmitResponseRequest request) =>
{
    var form = forms.FirstOrDefault(item => item.Id == formId && item.Published);
    if (form is null) return Results.NotFound();

    var errors = Validate(form, request.Answers);
    if (errors.Count > 0) return Results.BadRequest(errors);

    var response = new FormResponse($"resp-{responses.Count + 1}", formId, form.Version, request.Answers, DateTimeOffset.UtcNow);
    responses.Add(response);
    return Results.Created($"/api/forms/{formId}/responses/{response.Id}", response);
});

app.MapGet("/api/forms/{formId}/results", (string formId) =>
{
    var formResponses = responses.Where(response => response.FormId == formId).ToArray();
    var ratings = formResponses
        .Select(response => response.Answers.TryGetValue("q-rating", out var rating) ? rating : null)
        .Where(value => value is not null)
        .GroupBy(value => value!)
        .Select(group => new { rating = group.Key, count = group.Count() });
    return Results.Ok(new { total = formResponses.Length, ratings });
});

app.MapGet("/api/forms/{formId}/responses.csv", (string formId) =>
{
    var form = forms.FirstOrDefault(item => item.Id == formId);
    if (form is null) return Results.NotFound();
    var rows = responses.Where(response => response.FormId == formId).ToArray();
    var sb = new StringBuilder();
    sb.AppendLine(string.Join(",", form.Questions.Select(question => question.Id)));
    foreach (var row in rows)
    {
        sb.AppendLine(string.Join(",", form.Questions.Select(question => EscapeCsv(row.Answers.GetValueOrDefault(question.Id, "")))));
    }
    return Results.Text(sb.ToString(), "text/csv");
});

app.Run();

static List<string> Validate(FormDefinition form, Dictionary<string, string> answers)
{
    var errors = new List<string>();
    foreach (var question in form.Questions.Where(question => question.Required && IsVisible(question, answers)))
    {
        if (!answers.TryGetValue(question.Id, out var value) || string.IsNullOrWhiteSpace(value))
        {
            errors.Add($"{question.Id} is required.");
        }
    }
    return errors;
}

static bool IsVisible(Question question, Dictionary<string, string> answers)
{
    if (question.Condition is null) return true;
    var actual = answers.GetValueOrDefault(question.Condition.QuestionId);
    return question.Condition.Operator switch
    {
        "eq" => actual == question.Condition.Value,
        "lte" => decimal.TryParse(actual, out var left) && decimal.TryParse(question.Condition.Value, out var right) && left <= right,
        _ => false
    };
}

static string EscapeCsv(string value) => value.Contains(',') ? $"\"{value.Replace("\"", "\"\"")}\"" : value;

class FormDefinition(string id, string title, int version, List<Question> questions, bool published)
{
    public string Id { get; } = id;
    public string Title { get; } = title;
    public int Version { get; set; } = version;
    public List<Question> Questions { get; } = questions;
    public bool Published { get; set; } = published;
}
record Question(string Id, string Prompt, QuestionType Type, string[] Options, Condition? Condition, bool Required);
record Condition(string QuestionId, string Operator, string Value);
record FormResponse(string Id, string FormId, int SchemaVersion, Dictionary<string, string> Answers, DateTimeOffset SubmittedAt);
record SaveFormRequest(string Title, Question[] Questions);
record SubmitResponseRequest(Dictionary<string, string> Answers);
enum QuestionType { Text, Choice, Rating }
