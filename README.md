# Color_Switch

## ▶ Play in your browser
**[prateekkhohal.github.io/Color_Switch](https://prateekkhohal.github.io/Color_Switch/)** (no install, desktop browser)

**Hue Hop**: a colour-matching arcade game built in **Unity 6** and exported to **WebGL**.

**Controls**
- **Keyboard:** Space or ↑ to hop, P / Esc pause, M mute
- **Mouse:** click to hop
- **Touch:** tap to hop, II (pause) and M (mute) buttons

**Features**
- One-button play: pass only the rings and bars that match your colour, and swap orbs to recolour
- Star combo multiplier up to x5, with milestone effects every 10 points
- Difficulty ramps with score: double rings, faster bars and faster spin
- Juice on every hop and death: squash and stretch, hit-stop, screen shake and shatter
- Procedural audio: pitched hop chimes, a rising star arpeggio and a 110 BPM chord loop
- Neon palette on a gradient sky with parallax stars; title, HUD, pause and NEW BEST game-over screens

How it is built: segment-colour collision checked against each ring's rotation where the ball crosses it, an obstacle stream spawned and culled around the camera, vertex-coloured arc meshes, and the best score saved in PlayerPrefs.

The Unity 6 project is at the repo root, and the WebGL build is served from [`docs/`](docs/). Rebuild with **Build → WebGL** in the editor, or headless:
```
Unity -batchmode -quit -projectPath . -buildTarget WebGL -executeMethod WebGLBuilder.Build -outDir docs
```

Color Switch Game
