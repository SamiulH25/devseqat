# Using omp with Ironfield

Run `omp` from the project root. If it asks for credentials, type `/login` and choose a provider. Use `/model` to see available models. The session picker changes the current model without saving a new default.

## From the terminal

| Command | When to use it |
|---|---|
| `omp` | Start an interactive conversation. |
| `omp @docs/TOOLING.md "How do I capture just the title screen?"` | Attach a file to the opening question. `@` also works with screenshots. |
| `omp -p "Explain the campaign tick order. Do not edit files."` | Get one answer and exit. Print mode alone does **not** prevent edits. |
| `omp -c` | Continue the last session. |
| `omp -r` | Pick an older session. |
| `omp usage` | Check quota information reported by supported providers. |

## Give the task a clear boundary

For an investigation, say what evidence you want and where to stop:

> Trace how a campaign save is loaded. Show the files and methods that handle older saves. Stop before making changes.

For a fix, include the symptom, expected result and how to verify it:

> The settlement name clips at 1280×720. Keep the full name readable without widening the panel. Capture the affected screen, inspect it and check overflow.txt. Report the checks you ran.

For work that might be split up, put the model restriction in the prompt:

> Use only Muse Ember 1.1 Free for subagents. If you can't verify that exact model is available for delegation, do the work yourself.

Selecting the main model is not enough to enforce that restriction. Subagents can have separate model assignments.

## During a session

- Press `Esc` to interrupt a run. Check what already changed before redirecting it.
- Use `/compact Keep the reproduction steps, decisions and failing test` to shorten a long conversation while preserving the details you need.
- Use `/fork` to try another approach from the same conversation. It forks the chat, **not** the working tree. File edits remain shared.
- Use `/clear` to reset the active conversation context. It does not delete the saved history or undo edits.
