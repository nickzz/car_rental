
# Repository Instructions

## Engineering Standards

Before implementing or reviewing changes, read:

`.agents/rules/agents-rules.md`

This file defines the project's engineering
standards, technology stack, architecture,
implementation conventions and approval boundaries.

## Code Review

When reviewing pull requests, also read:

`.agents/rules/code-review-rules.md`

Follow the review instructions and severity
classifications defined in that file.

## General Rules

- Follow the existing application architecture.
- Do not introduce unnecessary dependencies.
- Do not modify unrelated files.
- Do not expose secrets or credentials.
- Prioritize correctness, security and maintainability.
- Provide evidence for reported issues.
- Never claim tests passed unless they were executed.

## Approval

- Never merge pull requests.
- Never deploy to production.
- Never bypass repository branch protection.
