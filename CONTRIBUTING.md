# Contributing to Sky

Sky is an English voice assistant for Windows. Useful contributions include small fixes to speech handling, accessible controls, reliable command routing and clearer error messages.

## Reproduce the problem

Check [existing issues](https://github.com/ant4ricksh/Sky/issues) first. Include the Windows build, Sky version, input mode, expected action and actual outcome. Use a fictional example. Keep microphone recordings, personal searches, desktop captures and unedited test logs off public issues.

For a recognition issue, try the same harmless phrase three ways.

1. Type “open calculator” and press Enter.
2. Tap the microphone and speak the command.
3. Turn on Live and say “Hey Sky, open calculator.”

This helps distinguish action routing, speech detection and wake handling. Report which step failed and whether the level meter moved. Follow [SECURITY.md](SECURITY.md) for a possible security issue.

## Submit a change

1. Fork the repository and create a branch from `main`.
2. Follow the [development guide](docs/development.md) to build and test on Windows x64.
3. Keep the change focused. Add a regression test for a bug or new command. Use synthetic examples in tests.
4. Open a pull request with the behavior change, test results and any untested cases. For a UI change, use the test wallpaper and check keyboard navigation.

Keep executable outputs, downloaded models and recordings out of Git. Document new dependencies in `app/Licenses`, pin their versions and verify downloads in `restore.ps1`.

## Review priorities

- A voice match must respect the wake session and microphone state.
- A new desktop action needs a clear target, validation and an explanation of when it runs.
- Model output must pass plan validation. Avoid unrestricted shell commands, blind typing and automatic execution of generated code.
- Preserve the offline path. Clearly explain any proposed data transfer before it happens.

Sky’s original code uses the [MIT license](LICENSE). Submit only work you have permission to contribute.
