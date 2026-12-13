# Security Policy

## Supported Versions

| Version | Supported |
| :--- | :--- |
| `1.0.x` (Latest Release) | :white_check_mark: Yes |

## Credential & Data Privacy

- **Local-Only Key Storage:** API keys for OpenRouter, Google Gemini, and OpenAI are stored exclusively on the user's machine in `%APPDATA%\CadAiAssistant\config.json` and are never embedded in source code or transmitted to third-party telemetry servers.
- **Per-Drawing Chat Logs:** Conversation histories are saved locally under `%APPDATA%\CadAiAssistant\History\`.
- **AutoLISP Execution Guardrails:** `CadExecutor.ValidateLisp` checks balanced parentheses, string literals, and `defun` structure before sending code to AutoCAD, while `CadExecutor.SanitizeLisp` strips unsafe/interactive commands.

## Reporting a Vulnerability

If you discover a security vulnerability, credential leak risk, or unsafe AutoLISP execution edge case:

1. **Do not** open a public GitHub Issue with exploit details.
2. Report it privately via GitHub's **Security Advisories** (*Security -> Advisories -> Report a vulnerability*) on the repository, or contact **Eng. Michael Elmashat** directly through his GitHub profile (`@MichaelElmashat`).
3. Include steps to reproduce, affected AutoCAD version / .NET target (`net472` or `net8.0-windows`), and any suggested remediation.
