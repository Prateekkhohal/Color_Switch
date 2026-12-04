# Hue Hop: design notes

## Pillars
1. One-button clarity: tap to hop, nothing else to learn.
2. Colour is the skill: you only pass what matches you, and you can change colour on the fly.
3. Rhythm: hop timing against turning rings and sliding bars.
4. Juice on every beat: each hop, star and swap has a sound, a burst or a pulse.

## Core loop
Hop up through obstacles. Collect stars (score, combo multiplier) and swap orbs (re-colour yourself).
Die on a colour mismatch or by falling off the bottom. Shatter, show the score and best, tap to retry.

## What was weak in the prototype
- **Unwinnable rings.** A four-colour ring is one colour per quarter. The ball crosses a ring at top and
  bottom, which are two quarters apart, so those two always differ. No ball colour could pass.
  Fix: rings use two colours alternating (c0 c1 c0 c1). The top and bottom crossings always share a colour.
- Ring stroke was drawn with LineRenderers (soft, uneven). Now crisp vertex-coloured arc meshes with a halo band.
- No feedback on hop, star or death beyond text. Now chimes, bursts, pulses, a shatter, shake and hit-stop.
- Stars had no meaning beyond +1. Now a combo multiplier, broken by a missed star.
- Difficulty was flat. Now tiered by score.
- The title sat on top of the first ring. The first ring now starts higher.
- No pause, no mute, no fades, no trail, no best-score feedback.

## Changes made
- **Game design:** per-obstacle colour rules (see above). Swap orbs are forced at least every second obstacle.
  Stars at ring centres, or above bars. Combo multiplier `1 + combo/3` (max x5). Missed star resets the combo.
  Milestones every 10 points (chord, hit-stop, shake).
- **Difficulty ramp (by score):** 0-4 rings only (turn 58 deg/s). 5-11 adds double rings (two counter-turning rings,
  four crossings) and sliding bars. 12+ adds faster bars (x1.7) and more double rings. Everything turns faster
  with score (up to x1.8 at 40).
- **Art:** palette below. Ring halo bands (alpha .22) and crisp core bands. Bars are 4-colour sliding strips with
  glow halos. Gold diamond stars with glow. Swap orbs are four-quadrant discs. Ball has a soft glow, a trail, and
  stretches on rise. Backdrop is a vertical gradient mesh with parallax starfield. Death shatters into 12 triangles.
- **Feel:** gravity hop, squash and stretch, hit-stop (90 ms on death), screen shake, fade-in on start and retry,
  dim overlays for title, death and pause. Hint fades after the first hop.
- **Audio:** hop chime per colour (C5, E5, G5, A5); star arpeggio that rises with combo; swap sweep; death noise
  and descending thud; looping 4-bar chord and arpeggio bed at 110 BPM. M mutes. Music starts on first gesture.
- **UI:** title "HUE HOP" tinted to the current colour, "tap to hop". HUD score, best, combo. Game-over screen with
  score, best, NEW BEST and retry after 0.6 s. Pause (P / Esc / II button) with a resume hint. Touch buttons II and M.
- **Persistence:** best score in PlayerPrefs `hueHopBest`, saved on death.

## Palette
| Role | Hex |
|---|---|
| Background top | #0a0c1d |
| Background bottom | #1f1748 |
| Teal (colour 0) | #2ee6c5 |
| Coral (colour 1) | #ff5d73 |
| Amber (colour 2) | #ffc93c |
| Violet (colour 3) | #8f6bff |
| Star gold | #fff1b8 |
| Text | #f4f5ff |
| Muted text | #8c93b8 |

## Not done
- Cross-shaped obstacles from the brief's ideas were not added. The ramp uses rings, double rings and bars.
- Additive glow. Sprites/Default uses alpha blending, so halos are soft alpha sprites rather than true additive.
