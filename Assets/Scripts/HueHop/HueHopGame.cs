using System.Collections.Generic;
using UnityEngine;

/// Hue Hop: tap to hop, and only pass through obstacle segments that match your colour.
/// Rings turn, bars slide, double rings stack, swap orbs re-colour you, stars build a combo multiplier.
/// Art: HueHopArt (procedural meshes and sprites). Sound: HueHopAudio (synthesized).
public class HueHopGame : MonoBehaviour
{
    const float W = 4.2f, H = 7.2f, GRAV = -15f, HOP = 6f, BR = .11f;
    const float RING_WIN = BR + .055f, BAR_WIN = BR + .09f, PICK_WIN = .24f;
    static readonly Color[] COLORS = { G.Hex("2ee6c5"), G.Hex("ff5d73"), G.Hex("ffc93c"), G.Hex("8f6bff") };
    static readonly Color TEXT = G.Hex("f4f5ff"), MUTED = G.Hex("8c93b8"), GOLD = G.Hex("fff1b8");

    enum State { Ready, Play, Paused, Dead }

    class Ring { public float r, rot, speed; public Transform pivot; public int[] ci; public Mesh halo, core; }
    class Obstacle { public bool bar; public float y, off, speed; public Transform root; public Ring[] rings; public List<Transform> segs = new List<Transform>(); }
    class Pickup { public bool star, done; public float y; public int col; public GameObject go; }
    class Spark { public SpriteRenderer sr; public Vector2 v; public float life, max; }
    class Shard { public Transform t; public Vector2 v; public float spin, life; public Mesh mesh; }
    class PulseFx { public Transform t; public SpriteRenderer sr; public float life, max, size; }

    State state = State.Ready;
    Camera cam;
    Transform world, bgRoot, ballRoot;
    SpriteRenderer ballSr, ballGlow;
    TrailRenderer trail;
    HueHopAudio audio;
    TouchUI touch;
    Transform[] stars;
    Vector2[] starBase;
    Spark[] sparks;
    float ballY, vy, camY, nextY;
    int color, score, best, combo, sinceSwap, planColor, prevAlt = -1;
    bool newBest, hopped;
    float deadT, hitStop, shake, fadeA, hintT;
    Vector2 shakeOff;
    readonly List<Obstacle> obstacles = new List<Obstacle>();
    readonly List<Pickup> pickups = new List<Pickup>();
    readonly List<Shard> shards = new List<Shard>();
    readonly List<PulseFx> pulses = new List<PulseFx>();

    int Mult => Mathf.Min(1 + combo / 3, 5);

    void Start()
    {
        best = PlayerPrefs.GetInt("hueHopBest", 0);
        cam = Camera.main;
        if (!cam) cam = new GameObject("Camera").AddComponent<Camera>();
        cam.orthographic = true;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = G.Hex("0a0c1d");
        cam.nearClipPlane = .1f; cam.farClipPlane = 50f;
        cam.transform.rotation = Quaternion.identity;

        audio = new HueHopAudio(transform);
        touch = new TouchUI().Button("pause", "II", .92f, .06f, .045f).Button("mute", "M", .82f, .06f, .045f);

        bgRoot = new GameObject("Backdrop").transform;
        var grad = HueHopArt.MeshObj("Gradient", bgRoot, HueHopArt.Gradient(20f, 7f, G.Hex("1f1748"), G.Hex("0a0c1d")), -10);
        grad.localPosition = new Vector3(0, 0, 6);
        stars = new Transform[56];
        starBase = new Vector2[stars.Length];
        for (int i = 0; i < stars.Length; i++)
        {
            starBase[i] = new Vector2(Random.Range(-8f, 8f), Random.value * 14f);
            stars[i] = G.SpriteObj("dot", G.Circle(), Vector2.zero, Vector2.one * Random.Range(.025f, .07f),
                new Color(.8f, .85f, 1f, Random.Range(.15f, .5f)), null, -5).transform;
        }

        sparks = new Spark[96];
        for (int i = 0; i < sparks.Length; i++)
        {
            sparks[i] = new Spark { sr = G.SpriteObj("spark", G.Circle(), Vector2.zero, Vector2.one * .1f, Color.white, transform, 12) };
            sparks[i].sr.enabled = false;
        }
        Restart(false);
    }

    void Restart(bool play)
    {
        foreach (var o in obstacles) if (o.rings != null) foreach (var R in o.rings) { HueHopArt.Free(R.halo); HueHopArt.Free(R.core); }
        foreach (var s in shards) HueHopArt.Free(s.mesh);
        if (world) Destroy(world.gameObject);
        world = new GameObject("World").transform;
        obstacles.Clear(); pickups.Clear(); shards.Clear(); pulses.Clear();
        foreach (var s in sparks) s.sr.enabled = false;

        ballY = -2.2f; vy = 0; camY = 0; nextY = 2.6f;
        color = 0; planColor = 0; prevAlt = -1; score = 0; combo = 0; newBest = false; sinceSwap = 2;
        deadT = 0; hitStop = 0; shake = 0; fadeA = 1;

        var b = new GameObject("Ball");
        b.transform.SetParent(world, false);
        ballRoot = b.transform;
        ballGlow = G.SpriteObj("glow", HueHopArt.Glow(), Vector2.zero, Vector2.one * .7f, Color.white, ballRoot, 9);
        ballSr = G.SpriteObj("ball", G.Circle(), Vector2.zero, Vector2.one * BR * 2, Color.white, ballRoot, 10);
        trail = b.AddComponent<TrailRenderer>();
        trail.sharedMaterial = G.LineMat();
        // Trail as wide as the ball with a round cap, so it reads as the ball streaking, not a thin line on it.
        trail.time = .14f; trail.startWidth = BR * 1.9f; trail.endWidth = BR * .4f;
        trail.numCornerVertices = 6; trail.numCapVertices = 8; trail.minVertexDistance = .02f; trail.sortingOrder = 8;
        SetBallColour();

        state = play ? State.Play : State.Ready;
        Fill();
    }

    void SetBallColour()
    {
        Color c = COLORS[color];
        ballSr.color = c;
        ballGlow.color = new Color(c.r, c.g, c.b, .35f);
        trail.startColor = c;
        trail.endColor = new Color(c.r, c.g, c.b, 0f);
    }

    void Fill()
    {
        while (nextY < camY + H * 1.5f) Spawn();
    }

    void Spawn()
    {
        // Difficulty ramp by score: rings only -> double rings and bars -> fast bars and more double rings.
        int tier = score < 5 ? 0 : score < 12 ? 1 : 2;
        float r = Random.value;
        int kind = 0;                                            // 0 ring, 1 double ring, 2 sliding bar
        if (tier == 1) kind = r < .45f ? 0 : r < .75f ? 1 : 2;
        else if (tier == 2) kind = r < .3f ? 0 : r < .55f ? 1 : 2;
        float spd = 1 + Mathf.Min(score, 40) * .02f;            // everything turns faster as the score climbs
        float dir = Random.value < .5f ? 1f : -1f;

        // Swap orbs sit in the gap below each obstacle. Decide it first: the ball reaches the orb before the obstacle,
        // so the obstacle is built for the colour the ball will have when it gets there (planColor).
        sinceSwap++;
        if (sinceSwap >= 2 || Random.value < .5f)
        {
            // The new colour is the second colour of the ring just passed (prevAlt). The ball can fall back
            // into that ring after the swap, so it must hold the new colour too. With no ring behind (start,
            // or a bar, which shows all four colours) any other colour will do.
            int nc = prevAlt;
            if (nc < 0 || nc == planColor) do nc = Random.Range(0, 4); while (nc == planColor);
            planColor = nc;
            AddPickup(false, nextY - 1.6f, nc);
            sinceSwap = 0;
        }

        var o = new Obstacle { bar = kind == 2, y = nextY };
        o.root = new GameObject(o.bar ? "Bar" : "Ring").transform;
        o.root.SetParent(world, false);
        o.root.localPosition = new Vector3(0, nextY, 0);
        float spacing;

        if (o.bar)
        {
            o.speed = (.8f + Random.value * .6f) * spd * (tier == 2 ? 1.7f : 1f) * dir;
            o.off = Random.value * W;
            float segW = W / 4;
            for (int k = -8; k < 8; k++)
            {
                Color c = COLORS[((k % 4) + 4) % 4];
                var s = G.SpriteObj("seg", G.Square(), Vector2.zero, new Vector2(segW - .04f, .16f), c, o.root, 5);
                G.SpriteObj("halo", HueHopArt.Glow(), Vector2.zero, new Vector2((segW + .1f) / (segW - .04f), .6f / .16f),
                    new Color(c.r, c.g, c.b, .3f), s.transform, 4);
                o.segs.Add(s.transform);
            }
            spacing = 3.2f;
            prevAlt = -1;   // bars show all four colours, so falling back onto one is always survivable
            AddPickup(true, nextY + .65f);
        }
        else
        {
            int n = kind == 1 ? 2 : 1;
            o.rings = new Ring[n];
            // Every ring of this obstacle uses the same two colours: the ball's colour on arrival (planColor)
            // and one other, which the next swap orb will hand out.
            int c0 = planColor, c1 = (c0 + Random.Range(1, 4)) % 4;
            prevAlt = c1;
            for (int i = 0; i < n; i++)
            {
                var R = new Ring();
                R.r = kind == 1 ? (i == 0 ? .52f : .9f) : .6f + Random.value * .2f;
                R.speed = (kind == 1 ? 40f : 58f) * spd * Random.Range(.8f, 1.2f) * (i == 0 ? dir : -dir);
                R.rot = Random.value * 360f;
                // Two colours alternate around the ring (c0 c1 c0 c1). The ball crosses the ring at top and
                // bottom, which are always two quarters apart, so the same colour is always on both crossings.
                R.ci = new[] { c0, c1, c0, c1 };
                var cols = new Color[4];
                for (int q = 0; q < 4; q++) cols[q] = COLORS[R.ci[q]];
                R.halo = HueHopArt.Arcs(R.r - .14f, R.r + .14f, HueHopArt.Fade(cols, .22f), 24);
                R.core = HueHopArt.Arcs(R.r - .05f, R.r + .05f, cols, 24);
                R.pivot = new GameObject("Turn").transform;
                R.pivot.SetParent(o.root, false);
                HueHopArt.MeshObj("halo", R.pivot, R.halo, 1);
                HueHopArt.MeshObj("core", R.pivot, R.core, 2);
                R.pivot.localRotation = Quaternion.Euler(0, 0, R.rot);
                o.rings[i] = R;
            }
            spacing = kind == 1 ? 3.7f : 3.3f;
            AddPickup(true, nextY);
        }

        obstacles.Add(o);
        nextY += spacing;
    }

    void AddPickup(bool star, float y, int col = 0)
    {
        var go = new GameObject(star ? "Star" : "Swap");
        go.transform.SetParent(world, false);
        go.transform.localPosition = new Vector3(0, y, 0);
        if (star)
        {
            G.SpriteObj("glow", HueHopArt.Glow(), Vector2.zero, Vector2.one * .6f, new Color(1f, .9f, .5f, .35f), go.transform, 5);
            var gem = G.SpriteObj("gem", G.Square(), Vector2.zero, Vector2.one * .17f, GOLD, go.transform, 7);
            gem.transform.localRotation = Quaternion.Euler(0, 0, 45);
        }
        else
        {
            G.SpriteObj("glow", HueHopArt.Glow(), Vector2.zero, Vector2.one * .62f, new Color(1, 1, 1, .22f), go.transform, 5);
            for (int i = 0; i < 4; i++)
                G.SpriteObj("q", G.Circle(), new Vector2(i % 2 == 0 ? -.06f : .06f, i < 2 ? .06f : -.06f), Vector2.one * .13f, COLORS[i], go.transform, 7);
        }
        pickups.Add(new Pickup { star = star, y = y, col = col, go = go });
    }

    static int BarColour(Obstacle o)
    {
        // Segment index k spans [off + k*segW - W/2, +segW); the one covering x = 0 is the ball's column.
        int k = Mathf.FloorToInt((W / 2f - o.off) / (W / 4f));
        return ((k % 4) + 4) % 4;
    }

    void Hop()
    {
        vy = HOP;
        hopped = true;
        trail.Clear();   // the ball reverses direction on a hop: restart the trail so it never folds back over the ball
        audio.Hop(color);
        Burst(ballY, COLORS[color], 5, 1.5f);
    }

    void Die()
    {
        state = State.Dead;
        deadT = 0;
        ballSr.enabled = false;
        ballGlow.enabled = false;
        trail.emitting = false;
        hitStop = .09f;
        shake = .4f;
        audio.Die();
        Burst(ballY, COLORS[color], 28, 4.5f);
        Pulse(ballY, COLORS[color], 3.2f);
        for (int i = 0; i < 12; i++)
        {
            float a = Random.value * Mathf.PI * 2, sp = 1.5f + Random.value * 3f;
            var t = HueHopArt.MeshObj("shard", world, HueHopArt.Shard(COLORS[color]), 11);
            t.localPosition = new Vector3(0, ballY, 0);
            shards.Add(new Shard
            {
                t = t, mesh = t.GetComponent<MeshFilter>().sharedMesh,
                v = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * sp,
                spin = Random.Range(-720f, 720f), life = .9f + Random.value * .4f
            });
        }
        newBest = score > best;
        if (newBest)
        {
            best = score;
            PlayerPrefs.SetInt("hueHopBest", best);
            PlayerPrefs.Save();
        }
    }

    void Burst(float y, Color c, int n, float speed)
    {
        for (int i = 0; i < n; i++)
        {
            Spark s = null;
            foreach (var q in sparks) if (!q.sr.enabled) { s = q; break; }
            if (s == null) return;
            float a = Random.value * Mathf.PI * 2, sp = speed * (.5f + Random.value * .8f);
            s.v = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * sp;
            s.max = s.life = .35f + Random.value * .3f;
            s.sr.transform.position = new Vector3(0, y, 0);
            s.sr.transform.localScale = Vector3.one * (.05f + Random.value * .06f);
            s.sr.color = c;
            s.sr.enabled = true;
        }
    }

    void Pulse(float y, Color c, float size)
    {
        var sr = G.SpriteObj("pulse", HueHopArt.Ring(), new Vector2(0, y), Vector2.one * .3f, c, world, 8);
        pulses.Add(new PulseFx { t = sr.transform, sr = sr, life = .5f, max = .5f, size = size });
    }

    void Update()
    {
        touch.Update();
        float dt = Mathf.Min(Time.deltaTime, 1f / 30f);
        float aspect = (float)Screen.width / Mathf.Max(1, Screen.height);
        cam.orthographicSize = Mathf.Max(H / 2, W / 2 / aspect);

        bool tap = Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.UpArrow) || touch.AnyTap ||
                   (!TouchUI.Enabled && Input.GetMouseButtonDown(0));
        bool pause = Input.GetKeyDown(KeyCode.P) || Input.GetKeyDown(KeyCode.Escape) || touch.Down("pause");
        if (Input.GetKeyDown(KeyCode.M) || touch.Down("mute")) audio.ToggleMute();
        if (tap || pause) audio.Unlock();

        if (pause && (state == State.Play || state == State.Paused))
        {
            state = state == State.Play ? State.Paused : State.Play;
            audio.SetPaused(state == State.Paused);
        }
        switch (state)
        {
            case State.Ready:
                if (tap) { state = State.Play; Hop(); }
                break;
            case State.Play:
                if (tap) Hop();
                break;
            case State.Paused:
                if (tap) { state = State.Play; audio.SetPaused(false); }
                break;
            case State.Dead:
                deadT += dt;
                if (tap && deadT > .6f) { Restart(true); Hop(); }
                break;
        }

        float sdt = state == State.Play ? dt : 0f;
        if (hitStop > 0) { hitStop -= dt; sdt = 0f; }
        float ambient = state == State.Play ? sdt : state == State.Ready ? dt * .5f : state == State.Dead ? dt * .3f : 0f;

        fadeA = Mathf.Max(0f, fadeA - dt * 2f);
        if (hopped) hintT += dt;
        shake = Mathf.Max(0f, shake - dt * 1.6f);
        shakeOff = Random.insideUnitCircle * shake * .35f;

        if (state == State.Play)
        {
            vy += GRAV * sdt;
            ballY += vy * sdt;
            float target = ballY + .05f * H;
            if (target > camY) camY = target;
        }

        foreach (var o in obstacles)
        {
            if (o.bar)
            {
                o.off = Mathf.Repeat(o.off + o.speed * ambient, W);
                float segW = W / 4;
                for (int i = 0; i < o.segs.Count; i++)
                    o.segs[i].localPosition = new Vector3(o.off + (i - 8) * segW + segW / 2 - W / 2, 0, 0);
            }
            else
                foreach (var R in o.rings)
                {
                    R.rot += R.speed * ambient;
                    R.pivot.localRotation = Quaternion.Euler(0, 0, R.rot);
                }
        }

        if (state == State.Play)
        {
            if (ballY < camY - cam.orthographicSize - .2f) Die();
            else Collide();
        }

        for (int i = pickups.Count - 1; i >= 0; i--)
        {
            var p = pickups[i];
            if (p.go) p.go.transform.Rotate(0, 0, (p.star ? 90f : -120f) * dt);
            if (p.y < camY - H)
            {
                if (p.go) Destroy(p.go);
                pickups.RemoveAt(i);
            }
        }
        for (int i = obstacles.Count - 1; i >= 0; i--)
        {
            var o = obstacles[i];
            if (o.y < camY - H)
            {
                if (o.rings != null) foreach (var R in o.rings) { HueHopArt.Free(R.halo); HueHopArt.Free(R.core); }
                Destroy(o.root.gameObject);
                obstacles.RemoveAt(i);
            }
        }
        Fill();

        // Ball visuals: stretch when rising, squash when falling fast.
        ballRoot.position = new Vector3(0, ballY, 0);
        float k = Mathf.Clamp01(Mathf.Abs(vy) / HOP) * .22f;
        ballSr.transform.localScale = new Vector3(BR * 2 * (1 - k), BR * 2 * (1 + k), 1);
        ballGlow.transform.localScale = Vector3.one * .7f * (1 + k);

        for (int i = 0; i < sparks.Length; i++)
        {
            var s = sparks[i];
            if (!s.sr.enabled) continue;
            s.life -= dt;
            if (s.life <= 0) { s.sr.enabled = false; continue; }
            s.sr.transform.position += (Vector3)(s.v * dt);
            s.v *= 1 - 2.5f * dt;
            var c = s.sr.color; c.a = s.life / s.max; s.sr.color = c;
        }
        for (int i = shards.Count - 1; i >= 0; i--)
        {
            var s = shards[i];
            s.life -= dt;
            s.v.y += GRAV * .6f * dt;
            s.t.position += (Vector3)(s.v * dt);
            s.t.Rotate(0, 0, s.spin * dt);
            s.t.localScale = Vector3.one * Mathf.Clamp01(s.life);
            if (s.life <= 0)
            {
                HueHopArt.Free(s.mesh);
                Destroy(s.t.gameObject);
                shards.RemoveAt(i);
            }
        }
        for (int i = pulses.Count - 1; i >= 0; i--)
        {
            var p = pulses[i];
            p.life -= dt;
            float t = 1 - Mathf.Clamp01(p.life / p.max), e = 1 - (1 - t) * (1 - t);
            p.t.localScale = Vector3.one * Mathf.Lerp(.3f, p.size, e);
            var c = p.sr.color; c.a = (1 - t) * .9f; p.sr.color = c;
            if (p.life <= 0) { Destroy(p.t.gameObject); pulses.RemoveAt(i); }
        }

        cam.transform.position = new Vector3(shakeOff.x, camY + shakeOff.y, -10f);
        bgRoot.position = new Vector3(0, camY, 0);
        for (int i = 0; i < stars.Length; i++)
            stars[i].position = new Vector3(starBase[i].x, camY + Mathf.Repeat(starBase[i].y - camY * .6f, 14f) - 7f, 0f);
    }

    void Collide()
    {
        foreach (var o in obstacles)
        {
            if (o.bar)
            {
                if (Mathf.Abs(ballY - o.y) < BAR_WIN && BarColour(o) != color) { Die(); return; }
                continue;
            }
            foreach (var R in o.rings)
                for (int sgn = -1; sgn <= 1; sgn += 2)
                {
                    if (Mathf.Abs(ballY - (o.y + sgn * R.r)) >= RING_WIN) continue;
                    // Crossing point in the ring's local angles; arc index = quarter it sits in.
                    float local = (sgn > 0 ? 90f : 270f) - R.rot;
                    int idx = Mathf.FloorToInt(Mathf.Repeat(local, 360f) / 90f) & 3;
                    if (R.ci[idx] != color) { Die(); return; }
                }
        }

        foreach (var p in pickups)
        {
            if (p.done) continue;
            if (Mathf.Abs(ballY - p.y) < PICK_WIN) Collect(p);
            else if (ballY > p.y + .3f)
            {
                if (p.star) combo = 0;   // missed star breaks the combo
                p.done = true;
            }
        }
    }

    void Collect(Pickup p)
    {
        p.done = true;
        if (p.go) { Destroy(p.go); p.go = null; }
        if (p.star)
        {
            int before = score;
            combo++;
            score += Mult;
            audio.Star(combo);
            Burst(p.y, GOLD, 12, 3f);
            Pulse(p.y, GOLD, 1.1f);
            if (score / 10 > before / 10)
            {
                audio.Milestone();
                hitStop = .05f;
                shake = .15f;
                Pulse(p.y, COLORS[color], 2.4f);
            }
        }
        else
        {
            int c = p.col;        // planned at spawn time, so the next obstacle always has this colour
            color = c;
            SetBallColour();
            trail.Clear();   // fresh trail in the new colour
            audio.Swap();
            Burst(p.y, COLORS[c], 16, 3.5f);
            Pulse(p.y, COLORS[c], 2f);
        }
    }

    void OnGUI()
    {
        float w = Screen.width, h = Screen.height;

        if (state != State.Ready)
        {
            G.Text(new Rect(h * .045f, h * .03f, w, h * .09f), score.ToString(), .072f);
            G.Text(new Rect(h * .047f, h * .12f, w, h * .04f), "best " + best, .026f, TextAnchor.UpperLeft, MUTED);
            if (combo > 0 && state == State.Play)
                G.Text(new Rect(h * .047f, h * .165f, w, h * .04f), "combo  x" + Mult + "   (" + combo + ")", .03f, TextAnchor.UpperLeft, COLORS[color]);
        }

        if (state == State.Ready)
        {
            G.Dim(.4f);
            G.Text(new Rect(0, h * .27f, w, h * .12f), "HUE HOP", .085f, TextAnchor.MiddleCenter, COLORS[color]);
            float pulse = .6f + .4f * Mathf.Sin(Time.time * 3f);
            G.Text(new Rect(0, h * .39f, w, h * .05f), "tap to hop", .034f, TextAnchor.MiddleCenter, new Color(1, 1, 1, pulse));
            G.Text(new Rect(0, h * .44f, w, h * .05f), "pass only through your own colour", .024f, TextAnchor.MiddleCenter, MUTED);
        }
        else if (state == State.Dead)
        {
            G.Dim(.55f);
            if (deadT > .2f)
            {
                G.Text(new Rect(0, h * .30f, w, h * .1f), "GAME OVER", .07f, TextAnchor.MiddleCenter, TEXT);
                G.Text(new Rect(0, h * .41f, w, h * .06f), "score  " + score, .04f, TextAnchor.MiddleCenter, TEXT);
                G.Text(new Rect(0, h * .48f, w, h * .05f), newBest ? "NEW BEST  " + best : "best  " + best, .03f,
                    TextAnchor.MiddleCenter, newBest ? COLORS[2] : MUTED);
                if (deadT > .6f)
                    G.Text(new Rect(0, h * .62f, w, h * .05f), "tap to retry", .032f, TextAnchor.MiddleCenter,
                        new Color(1, 1, 1, Mathf.Clamp01(.55f + .45f * Mathf.Sin(Time.time * 4f))));
            }
        }
        else if (state == State.Paused)
        {
            G.Dim(.5f);
            G.Text(new Rect(0, h * .38f, w, h * .1f), "PAUSED", .07f, TextAnchor.MiddleCenter, TEXT);
            G.Text(new Rect(0, h * .48f, w, h * .05f), "tap or P to resume", .03f, TextAnchor.MiddleCenter, MUTED);
            G.Text(new Rect(0, h * .53f, w, h * .05f), audio.Muted ? "sound off  (M)" : "sound on  (M)", .024f, TextAnchor.MiddleCenter, MUTED);
        }

        if (state == State.Play && hopped && hintT < 3f)
        {
            string hint = TouchUI.Enabled ? "tap to hop" : "space / click to hop    P pause    M mute";
            G.Text(new Rect(0, h * .9f, w, h * .05f), hint, .026f, TextAnchor.MiddleCenter, new Color(1, 1, 1, Mathf.Clamp01(3f - hintT)));
        }

        touch.Draw();
        if (fadeA > .01f) G.Dim(fadeA);
    }
}
