using System.Collections.Generic;
using UnityEngine;

/// Hue Hop: tap to hop upward, and only pass through obstacle segments that match your colour.
/// Rotating four-colour rings and sliding colour bars; swap orbs change your colour; stars score.
public class HueHopGame : MonoBehaviour
{
    const float W = 4.2f, H = 7.2f, GRAV = -15f, HOP = 5.2f, BR = .11f;
    static readonly Color[] COLORS = { G.Hex("2ee6c5"), G.Hex("ff5d73"), G.Hex("ffc93c"), G.Hex("8f6bff") };

    class Obstacle { public bool ring; public float y, r, rot, speed, off; public Transform root; public List<Transform> segs; }
    class Pickup { public bool star; public float y; public GameObject go; }
    class Particle { public Transform t; public Vector2 v; public float life; }

    enum State { Ready, Play, Dead }
    State state;
    Camera cam;
    Transform world, ballT;
    SpriteRenderer ballSr;
    float ballY, vy, camY, nextY;
    int color, score, best;
    readonly List<Obstacle> obstacles = new List<Obstacle>();
    readonly List<Pickup> pickups = new List<Pickup>();
    readonly List<Particle> particles = new List<Particle>();

    void Start()
    {
        best = PlayerPrefs.GetInt("hueHopBest", 0);
        cam = new GameObject("Camera").AddComponent<Camera>();
        cam.orthographic = true;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = G.Hex("0e0f1a");
        cam.transform.position = new Vector3(0, 0, -10);
        Restart();
    }

    void Restart()
    {
        if (world) Destroy(world.gameObject);
        world = new GameObject("World").transform;
        obstacles.Clear(); pickups.Clear(); particles.Clear();
        ballY = -2.2f; vy = 0; color = 0; score = 0; camY = 0; nextY = 1.6f;
        ballSr = G.SpriteObj("Ball", G.Circle(), new Vector2(0, ballY), Vector2.one * BR * 2, COLORS[0], world, 10);
        ballT = ballSr.transform;
        state = State.Ready;
        for (int i = 0; i < 4; i++) Spawn();
    }

    void Spawn()
    {
        bool ring = Random.value < .7f || obstacles.Count < 1;
        float speed = (.9f + Random.value * .8f + score * .04f) * (Random.value < .5f ? 1 : -1);
        var o = new Obstacle { ring = ring, y = nextY, speed = speed, segs = new List<Transform>() };
        o.root = new GameObject(ring ? "Ring" : "Bar").transform;
        o.root.SetParent(world); o.root.position = new Vector3(0, nextY, 0);
        if (ring)
        {
            o.r = .7f + Random.value * .3f;
            o.rot = Random.value * Mathf.PI * 2;
            for (int i = 0; i < 4; i++)
            {
                var lr = G.Line(o.root, COLORS[i], .16f, 16);
                lr.useWorldSpace = false;
                lr.sortingOrder = 5;
                for (int k = 0; k < 16; k++)
                {
                    float a = (i + .02f + .96f * k / 15f) * Mathf.PI / 2;
                    lr.SetPosition(k, new Vector3(Mathf.Cos(a) * o.r, Mathf.Sin(a) * o.r, 0));
                }
            }
            AddPickup(true, nextY);
        }
        else
        {
            o.speed *= .7f;
            o.off = Random.value * W;
            float segW = W / 4;
            for (int k = -8; k < 8; k++)
                o.segs.Add(G.SpriteObj("Seg", G.Square(), Vector2.zero, new Vector2(segW - .04f, .18f), COLORS[((k % 4) + 4) % 4], o.root, 5).transform);
            AddPickup(true, nextY + .6f);
        }
        AddPickup(false, nextY - 1.7f);
        obstacles.Add(o);
        nextY += 3.4f;
    }

    void AddPickup(bool star, float y)
    {
        var go = new GameObject(star ? "Star" : "Swap");
        go.transform.SetParent(world); go.transform.position = new Vector3(0, y, 0);
        if (star)
        {
            var s = G.SpriteObj("d", G.Square(), Vector2.zero, Vector2.one * .17f, Color.white, go.transform, 6);
            s.transform.localRotation = Quaternion.Euler(0, 0, 45);
        }
        else
            for (int i = 0; i < 4; i++)
                G.SpriteObj("q", G.Circle(), new Vector2(i % 2 == 0 ? -.06f : .06f, i < 2 ? .06f : -.06f), Vector2.one * .13f, COLORS[i], go.transform, 6);
        pickups.Add(new Pickup { star = star, y = y, go = go });
    }

    bool Tapped() =>
        Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.UpArrow) || Input.GetMouseButtonDown(0) ||
        (Input.touchCount > 0 && Input.GetTouch(0).phase == TouchPhase.Began);

    void Die()
    {
        state = State.Dead;
        ballSr.enabled = false;
        for (int i = 0; i < 40; i++)
        {
            float a = Random.value * Mathf.PI * 2, s = 1 + Random.value * 3;
            var p = G.SpriteObj("p", G.Square(), new Vector2(0, ballY), Vector2.one * .06f, COLORS[i % 4], world, 20);
            particles.Add(new Particle { t = p.transform, v = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * s, life = 1 });
        }
        if (score > best) { best = score; PlayerPrefs.SetInt("hueHopBest", best); }
    }

    static int SegAt(float angle, float rot)
    {
        float a = Mathf.Repeat(angle - rot, Mathf.PI * 2);
        return Mathf.FloorToInt(a / (Mathf.PI / 2)) % 4;
    }

    void Update()
    {
        float dt = Mathf.Min(Time.deltaTime, 1 / 30f);
        float aspect = (float)Screen.width / Screen.height;
        cam.orthographicSize = Mathf.Max(H / 2, W / 2 / aspect);

        if (Tapped())
        {
            if (state == State.Dead) { Restart(); return; }
            state = State.Play; vy = HOP;
        }

        foreach (var p in particles) { p.v.y += GRAV * .5f * dt; p.t.position += (Vector3)(p.v * dt); p.life -= dt; p.t.localScale = Vector3.one * .06f * Mathf.Max(p.life, 0); }

        foreach (var o in obstacles)
        {
            if (o.ring) { o.rot += o.speed * dt; o.root.localRotation = Quaternion.Euler(0, 0, o.rot * Mathf.Rad2Deg); }
            else
            {
                o.off = Mathf.Repeat(o.off + o.speed * dt, W);
                float segW = W / 4;
                for (int i = 0; i < o.segs.Count; i++)
                {
                    int k = i - 8;
                    o.segs[i].localPosition = new Vector3(o.off + k * segW + segW / 2 - W / 2, 0, 0);
                }
            }
        }

        if (state == State.Play)
        {
            vy += GRAV * dt; ballY += vy * dt;
            ballT.position = new Vector3(0, ballY, 0);
            float target = ballY + .05f * H;
            if (target > camY) camY = target;
            if (ballY < camY - cam.orthographicSize - .2f) Die();
            else Collide();

            while (nextY < camY + H * 1.5f) Spawn();
            for (int i = obstacles.Count - 1; i >= 0; i--)
                if (obstacles[i].y < camY - H) { Destroy(obstacles[i].root.gameObject); obstacles.RemoveAt(i); }
            for (int i = pickups.Count - 1; i >= 0; i--)
                if (pickups[i].y < camY - H) { if (pickups[i].go) Destroy(pickups[i].go); pickups.RemoveAt(i); }
        }
        cam.transform.position = new Vector3(0, camY, -10);
    }

    void Collide()
    {
        foreach (var o in obstacles)
        {
            if (o.ring)
            {
                // the ball only travels on the vertical axis through the ring centre: test top and bottom crossings
                foreach (int sign in new[] { -1, 1 })
                {
                    float edgeY = o.y + sign * o.r;
                    if (Mathf.Abs(ballY - edgeY) < .08f + BR - .02f)
                    {
                        float ang = sign > 0 ? Mathf.PI / 2 : -Mathf.PI / 2;
                        if (SegAt(ang, o.rot) != color) { Die(); return; }
                    }
                }
            }
            else if (Mathf.Abs(ballY - o.y) < .09f + BR - .02f)
            {
                float segW = W / 4;
                float local = Mathf.Repeat(W / 2 - o.off, W);
                if (Mathf.FloorToInt(local / segW) % 4 != color) { Die(); return; }
            }
        }
        foreach (var p in pickups)
        {
            if (!p.go || Mathf.Abs(ballY - p.y) > .22f) continue;
            Destroy(p.go); p.go = null;
            if (p.star) score++;
            else
            {
                int c; do c = Random.Range(0, 4); while (c == color);
                color = c; ballSr.color = COLORS[c];
            }
        }
    }

    void OnGUI()
    {
        float h = Screen.height;
        G.Text(new Rect(18, 10, 300, 60), score.ToString(), .06f);
        G.Text(new Rect(20, 10 + h * .07f, 300, 40), "best " + best, .025f, TextAnchor.UpperLeft, new Color(.7f, .7f, .8f));
        var full = new Rect(0, 0, Screen.width, h);
        if (state == State.Ready)
        {
            G.Text(new Rect(0, h * .55f, Screen.width, h * .1f), "HUE HOP", .07f, TextAnchor.MiddleCenter);
            G.Text(new Rect(0, h * .64f, Screen.width, h * .05f), "tap / click / space to hop", .03f, TextAnchor.MiddleCenter);
            G.Text(new Rect(0, h * .69f, Screen.width, h * .05f), "pass only through your own colour", .025f, TextAnchor.MiddleCenter, new Color(.7f, .7f, .8f));
        }
        if (state == State.Dead)
        {
            G.Text(new Rect(0, h * .42f, Screen.width, h * .1f), "GAME OVER", .065f, TextAnchor.MiddleCenter);
            G.Text(new Rect(0, h * .52f, Screen.width, h * .05f), "score " + score + "  ·  tap to retry", .03f, TextAnchor.MiddleCenter);
        }
    }
}
