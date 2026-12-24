# Poco de Pan

Local Windows desktop assistant using Ollama and Qwen3-VL. This development
version is based on the v1.1.1 release ZIP. Windows-specific actions require
Windows and installed applications. The model produces plans and creative
scripts, and the client runs the actual tools.

## Run on Windows

Install Python 3.12, Ollama and the model if needed:

```powershell
ollama pull qwen3-vl:8b-instruct-q4_K_M
```

Open PowerShell in this repository folder, then run

```powershell
py -3.12 -m venv .venv
.\.venv\Scripts\python.exe -m pip install -r requirements.txt
.\.venv\Scripts\python.exe .\poco_start.py
```

If Ollama is not running, open it from Start first. The orb opens its input
bubble when clicked. Right-click the orb for access, speed, microphone and
other settings. F8 stops a task and F9 toggles the microphone. Microphone
transcription uses CPU Faster Whisper small.en and may download its model
on first use. Spoken requests submit automatically while idle.

## Blender and Paint

Ask “Model a wooden chessboard in Blender” or use `/blender ...`.
Poco looks for Blender on PATH, in standard folders and among running
processes. Use **Settings** in the bubble or right-click the orb and choose
**Select Blender executable** if it is installed elsewhere. Projects are
saved under `%LOCALAPPDATA%\PocoDePan\projects`. A scene report and a
best-effort preview are generated alongside the .blend. Check the scene
visually for quality.

“Draw a sunset” traces in Paint. Follow the on-screen F6/F7 canvas-corner
instructions. `/paint ...` creates a color PNG and a replay. F8 stops work.

## Spotify

Try “Play El Centenario by Los Tucanes de Tijuana on Spotify”, “Pause Spotify”
or “Next song”. Keep the Spotify desktop app open. Windows accessibility
search depends on controls exposed by the installed Spotify version.
For catalog API search and playback, optionally choose **Connect Spotify**
from the orb menu. This requires your own Spotify developer app Client ID
and the redirect URI `http://127.0.0.1:8769/callback` registered in its
settings. Authorize in the browser. Playback availability depends on Spotify
account/app permissions and an active computer device. Tokens are protected
with Windows DPAPI. Never share a client secret or access token.

## Access and limits

Observe blocks actions. Ask permission requests approval. Full access runs
registered actions without per-action approval, including generated creative
Python under your Windows account. Review code in Ask mode when uncertain.
The planner can make mistakes. Browser sessions use a separate Brave
automation profile. Some apps, UI controls and logins require manual setup.
No universal desktop compatibility or successful Windows execution is
guaranteed. Model text alone cannot control the computer.

## Checks

```powershell
.\.venv\Scripts\python.exe -m unittest discover -s tests -v
.\.venv\Scripts\python.exe .\poco_start.py --check
.\.venv\Scripts\python.exe .\poco_start.py --test
```

The unit tests cover routing, validation and planner retries. The live test
requires Ollama and does not verify Windows UI, Spotify, Blender or audio.
The release builder produces the v1.1.1-style ZIP layout. Publishing a release
and updating an installed copy remain separate steps.



## Windows C# launcher

The separate WinForms launcher source is in [launcher](launcher/README.md). On Windows, double-click `Build_Poco_App.cmd` to compile and open it. The launcher shows its version and installed assistant release, can start the Spotify setup helper, stores custom app executable paths locally, and displays recent timing and error logs. The matching Poco app reads saved app paths from `%LOCALAPPDATA%\\PocoDePan\\app_paths.json`.

