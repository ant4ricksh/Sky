# Development and verification

## Components

| Path | Responsibility |
| --- | --- |
| [Voice.cs](../src/Voice.cs) and [Inputs.cs](../src/Inputs.cs) | Windows capture, device selection, mute state and speech playback |
| [AudioFrontEnd.cs](../src/AudioFrontEnd.cs) | High-pass filtering, gain and command normalization |
| [SpeechDecoder.cs](../src/SpeechDecoder.cs) | Silero VAD, pre-roll, endpoint detection and memory limits |
| [SpeechCheck.cs](../src/SpeechCheck.cs) | Whisper process, in-memory WAV input, cancellation and transcript routing |
| [Session.cs](../src/Session.cs) | Wake phrase, 30-second window and approval handling |
| [Actions.cs](../src/Actions.cs) and [Planner.cs](../src/Planner.cs) | Built-in commands, structured plans, validation and execution |
| [Ollama.cs](../src/Ollama.cs) | Optional installation and local model requests |
| [Sky.html](../src/Sky.html) and [app.js](../src/app.js) | WebView2 controls, input graph and UI states |
| [Refraction.cs](../src/Refraction.cs) and [lens.frag](../src/lens.frag) | Desktop sampling and glass rendering |

## Speech path

NAudio delivers 16 kHz mono PCM in 100 ms buffers. The detector keeps up to 400 ms of leading sound and waits for 700 ms of quiet. Utterances over 25 seconds are discarded. Whisper receives a WAV stream through standard input. A short ambiguous standalone wake phrase can receive a second decode. Only the exact normalized wake phrase can activate that retry.

The UI rejects results from a stopped microphone or a changed plan. A single queued phrase can follow a wake call while recognition is still running. During a spoken reply the capture path suppresses input to limit self-triggering.

## Build and test

Run these commands from a Windows x64 checkout. The restore script uses the .NET Framework compiler and caches verified archives in `.cache`.

```powershell
.\restore.ps1
.\src\build.ps1 -SmokeTest
```

The smoke executable tests parsing, the native voice activity detector, silence rejection, query handling and selected plan restrictions. It does not open the microphone or run desktop actions. Run the same commands locally before submitting a change.

### Desktop integration

Use a Windows desktop with WebView2, an English speech synthesis voice, Edge and VS Code installed. Start with a writable test directory. The test uses synthesized speech, simulated launches and a mock planner. Allow time for the full 30-second timeout and CPU transcription.

```powershell
$exe = (Resolve-Path .\app\Sky.exe).Path
$dir = New-Item -ItemType Directory -Force .\.cache\tests
Start-Process -FilePath $exe -ArgumentList '--test' -WorkingDirectory $dir.FullName -WindowStyle Hidden -Wait
Get-Content .\.cache\tests\test.log
```

Look for `Complete` at the end. Test output includes UI previews, sample drafts, synthetic transcripts and a local device name. Keep logs private. Set `SKY_TEST_OLLAMA=1` only when testing a configured local model.

### Manual release checks

- Try a clean extraction on Windows. Check Lite before installing optional AI.
- Test a quiet voice, normal voice, a pause after “Hey Sky,” a similar phrase such as “hey guys,” and follow-ups after the timer expires.
- Test the mute switch and a microphone change. Confirm Live stays off after stopping capture.
- Confirm Cancel discards a proposed plan. Test UI scaling, keyboard access and the blur fallback.
- Publish only the reviewed runtime, source, notices, tests and guide. Exclude caches, local profiles, recordings, logs and diagnostic binaries. Record the archive SHA-256 in the release notes.
