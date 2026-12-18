# Sculta for Arena Survival

Use Sculta for new rigid props such as housings, brackets, and arena fixtures. Keep the
editable `.sculta` source here. It is an offline art tool, not a Unity runtime dependency.
Keep existing textured or animated Unity models unless the task calls for replacing them.

From `Tools/Sculta`, with Node.js 18 or later:

```powershell
npm ci --ignore-scripts
npm run sculta -- --version
New-Item -ItemType Directory -Force out | Out-Null
npm run sculta -- eval --strict --scene --pivot base --out out/signal-panel.glb --render out/signal-panel.png --draw out/signal-panel.svg signal-panel.sculta
```

Use meters. Inspect each part's report (`WT=ok`, `NM=0`, `B=0`), check the PNG and
dimensions, and verify scale, orientation, materials, and collision in Unity before
using any export in a scene. Leave `--strict` on. When rebuilding a multipart asset,
use `--scene` so its separate materials and parts survive export.

`signal-panel.sculta` is an original prototype made for this course on 2026-12-18,
using Sculta 0.4.7 and the arena's blue palette. No third-party mesh or texture was used.
The CLI package is GPL-3.0-or-later and stays outside `Assets`. The example is not
imported or approved as a replacement for the existing signal panel.
