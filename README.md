# Color_Switch

## ▶ Play in your browser
**[prateekkhohal.github.io/Color_Switch](https://prateekkhohal.github.io/Color_Switch/)** (no install, desktop browser)

**Hue Hop**: a colour-matching arcade game built in **Unity 6** and exported to **WebGL**.
- **Tap / click / Space** to hop upward
- Pass only through the segment that matches your colour. Rotating four-colour rings and sliding colour bars, swap orbs change your colour, stars score. Speed rises with your score.

How it is built: segment-colour collision that checks the ring's rotation angle where the ball crosses it, an endless obstacle stream that is spawned and culled around the camera, and a best score saved in PlayerPrefs. The Unity 6 project is at the repo root, and the WebGL build is served from [`docs/`](docs/). Rebuild with **Build → WebGL** in the editor, or headless:
```
Unity -batchmode -quit -projectPath . -buildTarget WebGL -executeMethod WebGLBuilder.Build -outDir docs
```

Color Switch Game
