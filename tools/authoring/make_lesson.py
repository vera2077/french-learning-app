"""Compact lesson factory for curriculum authoring."""

def vocab(fr, en, g=None, ef="", ee=""):
    return (fr, en, g, ef, ee)

def lesson(*, title, topic, summary, objectives, grammar, objective_fr, objective,
           warmup_fr, warmup, example_fr, example, listening_fr, listening,
           practice_fr, practice, prompt_fr, prompt, recap_fr, recap, section_objective,
           vocab, focus_fr, focus_options, focus_answer, focus_explanation,
           listen_options, listen_explanation, fill_prompt, fill_fr, fill_options,
           fill_answer, fill_explanation, word_order, translation, dictation,
           dictation_explanation, writing, input, extra_speaking=None,
           dialogue=None, reading=None, reading_checks=None, dialogue_completion=None):
    if isinstance(reading, dict):
        reading = [reading]
    exercises = dict(
        focus_fr=focus_fr, focus_example=example_fr, focus_options=focus_options,
        focus_answer=focus_answer, focus_explanation=focus_explanation,
        listen=listening_fr, listen_options=listen_options,
        listen_explanation=listen_explanation, fill_prompt=fill_prompt,
        fill_fr=fill_fr, fill_options=fill_options, fill_answer=fill_answer,
        fill_explanation=fill_explanation, word_order=word_order,
        translation=translation, dictation=dictation,
        dictation_explanation=dictation_explanation, writing=writing)
    if dialogue_completion is not None:
        exercises["dialogue_completion"] = dialogue_completion
    if reading_checks is not None:
        if reading:
            reading_checks = [dict(c) for c in reading_checks]
            for c in reading_checks:
                c.setdefault("passage", reading[0]["fr"])
        exercises["reading_checks"] = reading_checks
    out = dict(title=title, topic=topic, summary=summary, objectives=objectives,
               grammar=grammar, objective_fr=objective_fr, objective=objective,
               warmup_fr=warmup_fr, warmup=warmup, example_fr=example_fr,
               example=example, listening_fr=listening_fr, listening=listening,
               practice_fr=practice_fr, practice=practice, prompt_fr=prompt_fr,
               prompt=prompt, recap_fr=recap_fr, recap=recap,
               section_objective=section_objective, exercises=exercises,
               input=input, vocab=vocab)
    if extra_speaking is not None:
        out["extra_speaking"] = extra_speaking
    if dialogue is not None:
        out["dialogue"] = dialogue
    if reading is not None:
        out["reading"] = reading
    return out
