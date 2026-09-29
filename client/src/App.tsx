import { useMemo, useState } from "react";

type Question = { id: string; prompt: string; type: "text" | "choice" | "rating"; required: boolean; condition?: { questionId: string; operator: "lte"; value: string } };

const questions: Question[] = [
  { id: "q-name", prompt: "What is your name?", type: "text", required: true },
  { id: "q-rating", prompt: "How was the experience?", type: "rating", required: true },
  { id: "q-followup", prompt: "What should we improve?", type: "text", required: false, condition: { questionId: "q-rating", operator: "lte", value: "3" } }
];

export default function App() {
  const [answers, setAnswers] = useState<Record<string, string>>({ "q-rating": "4" });
  const visible = useMemo(() => questions.filter((question) => !question.condition || Number(answers[question.condition.questionId] || 0) <= Number(question.condition.value)), [answers]);

  return (
    <main>
      <section className="builder">
        <h1>Form Builder</h1>
        {questions.map((question) => (
          <article key={question.id}>
            <strong>{question.prompt}</strong>
            <span>{question.type}{question.condition ? " with condition" : ""}</span>
          </article>
        ))}
      </section>

      <section className="preview">
        <h2>Public preview</h2>
        {visible.map((question) => (
          <label key={question.id}>
            {question.prompt}
            <input
              value={answers[question.id] || ""}
              type={question.type === "rating" ? "number" : "text"}
              min={question.type === "rating" ? 1 : undefined}
              max={question.type === "rating" ? 5 : undefined}
              onChange={(event) => setAnswers({ ...answers, [question.id]: event.target.value })}
            />
          </label>
        ))}
        <div className="dashboard">
          <strong>Results dashboard</strong>
          <p>Responses: 128 | Average rating: 4.2 | CSV export ready</p>
        </div>
      </section>
    </main>
  );
}
