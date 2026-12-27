![Sky · Offline voice control for Windows](docs/sky.svg)

# Sky

**Say “Hey Sky, open Calculator.”** Sky opens the app and gives you 30 seconds to ask for something else. Say “open downloads” or “search YouTube for jazz” without repeating the wake phrase.

[**Download for Windows x64**](https://github.com/ant4ricksh/Sky/releases/tag/v0.11.0) · [Voice commands](#voice-commands) · [Build from source](#build-from-source) · [Contribute](CONTRIBUTING.md) · [MIT license](LICENSE)

## Get started

1. Download **Sky-Windows-x64.zip** from the release assets. Extract the entire archive, then open `app\Sky.exe`. Keep the files together. This preview is unsigned.
2. Choose **Use Lite mode**. English speech recognition and common commands are included. You can add local AI later.
3. Tap the **microphone** for one request or turn on **Live** and say “Hey Sky.” Wait for the chime or countdown, then speak. You can also say the wake phrase and request together.
4. Say **“Go to sleep”** to return to wake listening. Switch **Live** off to stop the microphone. Folding the bubble keeps Live running.

Sky runs on 64-bit Windows 10 22H2 or later with .NET Framework 4.8 and the Microsoft Edge WebView2 Runtime. You can type a request and press Enter if you prefer the keyboard.

## Sky on the desktop

| Folded bubble | Listening |
| :---: | :---: |
| ![Compact glass bubble with a cloud icon](docs/orb.png) | ![Live microphone levels in the expanded panel](docs/scope.png) |
| **Planning locally** | **Review before running** |
| ![The waveform during local planning](docs/working.png) | ![A search and a draft with Run and Cancel buttons](docs/review.png) |

These app captures use a test wallpaper, simulated input levels and a sample plan. Drag the glass to move Sky. Press **Esc** to fold it. Open the sparkle menu to select a microphone, adjust the glass, read Help or quit.

## Voice commands

| Say this | What happens |
| --- | --- |
| “Open notes” | Opens Notepad |
| “Open Edge and search YouTube for Gyan Therapy” | Opens YouTube results in Edge |
| “Open VS Code” | Launches the installed editor |
| “Volume down” | Lowers system volume |
| “What time is it?” | Reads the time |
| “Open VS Code and type code for two matrix multiplication in C” | Opens a bundled C example as a new draft |
| “Write a Python program that lists prime numbers in VS Code” | Asks optional local AI to propose a draft |

Built-in commands run immediately. Each accepted command renews the 30-second window. Sky can request a launch, but it cannot verify that every browser tab or editor opened successfully.

### Optional local AI

Choose **Set up local AI** for multi-step planning and custom drafts. Setup reuses Ollama or installs it with WinGet, accepting the package and source agreements. It downloads Qwen3 4B Instruct (about 2.5 GB). Allow at least 7 GB of free space plus temporary storage. Setup needs internet access. Sky connects to Ollama at `127.0.0.1:11434`.

Review the steps. In Live, wait for the readback to finish, then say **“Run it”** or **“Cancel.”** You can also use the buttons. Stopping a plan cannot undo completed actions. Inspect generated code in `Documents\Sky Drafts` before running it yourself.

## Speech and privacy

- The microphone starts off. Silero VAD detects speech. Whisper Small English transcribes it on your computer. Both models ship in the Windows ZIP. Speech recognition needs no account, API key or Ollama installation.
- Live processes nearby speech locally even while waiting for “Hey Sky.” Sky buffers up to 25 seconds per utterance in memory. Normal operation does not save audio or transcripts. Other people or speakers can trigger commands.
- Web searches send the query to your chosen service. Drafts remain on disk.
- **Refract desktop** samples the area behind the panel locally. When active, it excludes Sky from screen captures. Turn it off for screen sharing. Adjust **Frost** for readability.

## Troubleshooting

**Sky misses words.** Select the right input in the sparkle menu, then turn Live back on. Watch the level bars. Try the mic button and say “open calculator” without the wake phrase. If the bars stay flat, check Windows microphone permissions and mute settings.

**Recognition takes a moment.** Pause after a request. Processing time depends on your CPU and phrase length. Accents, quiet speech and background audio can affect accuracy.

**Speech unavailable.** Extract the complete release again. Check that `app\transcribe` contains both models and the helper. The automatically generated source archives need a build first.

## Build from source

On Windows x64 with .NET Framework 4.8, PowerShell, curl and tar, run these commands from the repository root.

```powershell
.\restore.ps1
.\src\build.ps1 -SmokeTest
.\app\Sky.exe
```

The restore script downloads pinned dependencies, checks their SHA-256 digests and builds Sky. Use `src\build.ps1` alone for subsequent builds. See the [architecture and testing guide](docs/development.md) for the full Windows test suite.

## Contributing

[Report a bug](https://github.com/ant4ricksh/Sky/issues/new/choose) with your Windows version and a sanitized phrase that reproduces the problem. See [CONTRIBUTING.md](CONTRIBUTING.md) for review guidance and [SECURITY.md](SECURITY.md) for private reporting.

Sky’s original code is [MIT licensed](LICENSE). Bundled libraries and models retain their [own licenses](app/Licenses/Components.txt).
