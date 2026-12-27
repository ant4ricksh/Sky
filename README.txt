SKY 0.11  |  WINDOWS x64 PREVIEW

1. Extract the entire ZIP. Open app\Sky.exe. Keep the adjacent files together.
   Requires Windows 10 22H2 or later, .NET Framework 4.8 and Edge WebView2.
   This preview is unsigned. No Python or Node installation is needed.
2. Choose Lite for built-in commands, or Set up local AI for planning.
   Tap the sparkle for settings, AI, Help and Quit. Click the bubble to
   expand it. Drag the glass to move it. Press Esc or tap the short bar at the top to fold it.
3. Press the mic for one command or enable Live for hands-free use.
   Say "Hey Sky, open calculator" or "Hey Sky", wait for a chime, then give
   your request within 30 seconds. Each command renews the 30-second
   window for follow-ups. Say "go to sleep" to return to idle early. Idle
   listens for the wake phrase. Switch Live off to stop the microphone.
   Type and press Enter as a fallback.
   In Live, wait for the plan readback to finish and say "Run it" or
   "Cancel". You can also click the buttons. Live plans expire after 30 seconds of waiting, typed plans after 45.
   Common commands run immediately. "Hey Sky stop" during AI work can
   cancel generation or stop between steps. Completed actions remain.

Try
  "Open Edge and search YouTube for Gyan Therapy"
  "Open notes", "volume up", "what time is it", "open downloads"
  "Open VS Code and type code for two matrix multiplication in C"
  With AI, "Search GitHub for audio in Edge and write a Python program to
  read a WAV file in VS Code". Start questions with "ask".

AI setup
  Setup authorizes WinGet to install Ollama, accepting package and source
  agreements, then downloads Qwen3 4B Instruct (2.5 GB). Allow 7+ GB free
  plus temporary space. Existing installs are reused. An internet connection,
  Windows App Installer and sufficient RAM are needed. If WinGet fails,
  install from https://ollama.com/download/windows then retry AI setup.
  Ollama runs separately and can remain running after Sky quits. Lite mode
  does not remove it. Sky connects to Ollama on 127.0.0.1:11434.

Privacy and scope
  The microphone starts off. Live keeps listening when folded. Switch Live
  off before private conversations. Other voices or audio can trigger Sky.
  Both modes use Silero to detect speech and Whisper Small English to
  recognize commands. Live processes nearby speech locally while idle,
  even when folded. Wait for the chime or countdown after "Hey Sky".
  Raw speech stays in memory (up to 25 seconds per utterance). Sky pipes
  it to the bundled local helper without writing a recording. Wait for the approval prompt before
  saying "run it" or "cancel". Recognition can still miss names and accents.
  Speech recognition is local. Sky does not log audio or transcripts.
  Browser searches send your query to the selected provider.
  Review every plan. Do not use Sky for sensitive or high-stakes tasks.
  It can combine up to six supported steps. It does not read whole pages,
  see the screen or freely navigate arbitrary software. Results report
  launch requests, not verified browser or editor outcomes.
  Supported apps include Edge, Chrome, default browser, YouTube, Explorer,
  Downloads, Documents, Music, Notepad, Calculator, Paint, VS Code and Settings.
  Search supports YouTube, Google, Bing, GitHub, Maps, Wikipedia, DuckDuckGo.
  Exact English button and field names can work in a single accessible
  Edge, Chrome, Calculator, Notepad, Settings or Paint window. Filling a
  field replaces its contents. UI availability varies by Windows version.
  Drafts use unique names in Documents\Sky Drafts. Sky opens code in VS
  Code and text in Notepad. Inspect generated code. Sky does not execute it.

Troubleshooting and development
  Select your input in the sparkle menu. If muted, unmute it in Windows
  or with the laptop microphone key and tap the mic again. Sky never
  unmutes your microphone. The scrolling graph shows six seconds of peak
  audio levels. If flat, check Windows input settings and permissions.
  Speech previews are hidden. Use the wake phrase once per session.
  Whisper may miss names and accents. Preferences and WebView2 profile
  are in %LOCALAPPDATA%\SkyVoice. Quit before removing the extracted folder.
  Edit src\Sky.html, app.js, lens.js, lens.frag and the C# files. Rebuild using src\build.ps1 with the
  included app dependencies. Run app\Sky.exe --test from a writable scratch
  folder for UI, synthesized English speech and mock planner checks. Tests
  expect Edge, VS Code and English speech synthesis. They create test.log,
  PNG previews and sample drafts. See app\Licenses for dependency notices.
  Use Frost in the sparkle menu to adjust the glass. It starts at 60%.
  Set it to 0% for clear glass or raise it to soften the background.
  Sky uses a 100 px bubble and 332 x 174 px main panel. For live glass,
  Sky samples the rectangle behind the window locally, downscales it
  and bends it with WebGL. These pixels are never saved or uploaded.
  To avoid visual feedback, Windows excludes Sky from screen capture.
  Open the sparkle menu and turn off Refract desktop to allow screenshots
  or screen sharing and use native blur without sampling. This preference
  is saved. Blur may vary with your Windows graphics settings.
  For release testing, check clean Windows systems, live microphones, AI
  installation, model behavior, control targeting and cancellation. Review
  all dependency licensing including native runtimes, and sign the release.



