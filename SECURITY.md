# Security

Sky is a Windows preview with local desktop access. Use the latest release when reproducing a problem. Older preview builds do not have a separate maintenance branch.

## Report privately

Use **Security → Report a vulnerability** on the repository if available. If GitHub does not offer that option, open an issue titled **Private security contact requested** with no technical details. Wait for a private channel before sharing reproduction steps.

Include the affected version, Windows build, which mode was active, what permission or confirmation you expected and what occurred. Remove personal paths, audio, transcripts and credentials. Never attach a full desktop recording or an unedited log.

## Boundaries to keep in mind

- The wake phrase does not authenticate the speaker. Nearby people and playback can issue commands. Turn Live off before a private conversation.
- Simple commands such as web searches run immediately. Inspect proposed AI steps, particularly actions that replace a field’s contents.
- Sky uses local speech models and connects to Ollama on loopback. Search queries go to external providers. Installing optional AI downloads software and model files.
- The glass effect reads pixels beneath the window locally. Disable **Refract desktop** if you prefer the blur fallback.
- Preview builds are unsigned. Download from this repository’s Releases page and compare the ZIP digest to the release notes.
