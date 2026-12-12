# Repository guidance

## Project
- This repository contains an ASP.NET Core API.
- Follow the existing solution structure and target framework.
- Prefer existing dependencies over adding new packages.

## Engineering rules
- Keep changes focused on the requested task.
- Preserve public API compatibility unless explicitly asked otherwise.
- Never commit secrets or production credentials.
- Do not invent requirements, endpoints, or configuration values.
- Ask for clarification when important requirements are ambiguous.

## Verification
- Build and run relevant tests after changing code when tools permit.
- Use dotnet format to check formatting.
- Report which checks ran and their results.
- If checks cannot run, say so clearly.

## Completion report
- Summarize changes.
- List tests or checks performed.
- Identify remaining risks or follow-up work.

## Learning and retros
- Use docs/ai/retro-template.md for repeated mistakes, missed checks,
  or unclear repository guidance.
- Prefer improving versioned instructions over relying on conversational memory.
- Propose the smallest durable rule that would have prevented the issue.
- Do not create retros for one-off mistakes without reusable lessons.

