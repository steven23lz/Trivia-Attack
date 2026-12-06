"""Appends questions to Assets/StreamingAssets/Questions/<subject>.json and checks the whole file.

Usage from the project root: python Docs/questions/add_questions.py <subject> <chunk.py>
The chunk file defines QUESTIONS = [(difficulty, topic, question, [correct, wrong, wrong, wrong], hint, explanation), ...]
(the correct choice first; QuestionBank shuffles) and optionally TOPICS = {"<existing id>": "<topic>"} to tag
questions already in the file. New ids continue the file's numbering. The file keeps one question per line, and
questions are ordered easy, medium, hard (ids never change, so saves still know which were asked).

Checks: 4 different choices, a valid answer, a known difficulty, no empty text, and no question asked twice (same
prompt with the same answer).
"""
import json
import runpy
import sys

DIFFICULTIES = ["easy", "medium", "hard"]


def load(path):
    with open(path, encoding="utf-8") as f:
        return json.load(f)


def save(path, data):
    lines = [json.dumps(q, ensure_ascii=False) for q in data["questions"]]
    text = ('{\n  "subject": ' + json.dumps(data["subject"]) + ',\n  "questions": [\n    ' + ",\n    ".join(lines)
            + "\n  ]\n}\n")
    with open(path, "w", encoding="utf-8") as f:
        f.write(text)


def check(data):
    seen_text, seen_ids = set(), set()
    for q in data["questions"]:
        where = q.get("id", "?")
        assert q["difficulty"] in DIFFICULTIES, f"{where}: bad difficulty {q['difficulty']}"
        # Case-sensitive: a capitalisation question's choices differ only in case.
        assert len(q["choices"]) == 4 and len(set(c.strip() for c in q["choices"])) == 4, f"{where}: needs 4 different choices"
        assert 0 <= q["answer"] < 4, f"{where}: bad answer index"
        for field in ("question", "hint", "explanation"):
            assert q[field].strip(), f"{where}: empty {field}"
        # The same prompt may appear with different choices ("Which word is spelled correctly?").
        key = " ".join(q["question"].lower().split()) + " | " + q["choices"][q["answer"]].lower()
        assert key not in seen_text, f"{where}: duplicate question: {q['question']}"
        assert q["id"] not in seen_ids, f"{where}: duplicate id"
        seen_text.add(key)
        seen_ids.add(q["id"])


def main():
    subject, chunk = sys.argv[1], sys.argv[2]
    path = f"Assets/StreamingAssets/Questions/{subject}.json"
    data = load(path)
    content = runpy.run_path(chunk)
    for qid, topic in content.get("TOPICS", {}).items():
        match = [q for q in data["questions"] if q["id"] == qid]
        assert match, f"no question {qid} to tag"
        match[0]["topic"] = topic

    numbers = [int(q["id"].rsplit("-", 1)[1]) for q in data["questions"]]
    next_number = max(numbers, default=0) + 1
    for difficulty, topic, question, choices, hint, explanation in content.get("QUESTIONS", []):
        data["questions"].append({"id": f"{subject}-{next_number:03d}", "difficulty": difficulty, "topic": topic,
                                  "question": question, "choices": list(choices), "answer": 0, "hint": hint,
                                  "explanation": explanation})
        next_number += 1

    data["questions"].sort(key=lambda q: (DIFFICULTIES.index(q["difficulty"]), int(q["id"].rsplit("-", 1)[1])))
    check(data)
    save(path, data)
    counts = {d: sum(q["difficulty"] == d for q in data["questions"]) for d in DIFFICULTIES}
    untagged = sum(not q.get("topic") for q in data["questions"])
    print(f"{subject}: {len(data['questions'])} questions {counts}, {untagged} without a topic")


if __name__ == "__main__":
    main()
