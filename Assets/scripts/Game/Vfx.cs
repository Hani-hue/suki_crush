using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace SukiCrush
{
    /// <summary>Isi Resources/VFX/Atlas.png (4x4), urut dari kiri atas.</summary>
    public enum Fx
    {
        Glow, Ring, Flare, Comet,
        Crescent, Circle, Shard, Rays,
        Flame, Dome, Star, Beam,
        Plus, Chevron, Smoke, Claws
    }

    /// <summary>
    /// Semua efek visual. Partikel digambar sebagai satu mesh di canvas paling atas, jadi ringan
    /// dan tetap terlihat di atas panel HUD. Posisi dan ukuran memakai unit dunia.
    /// </summary>
    public class Vfx : MaskableGraphic
    {
        class P
        {
            public Fx Cell;
            public Vector2 Pos, Vel, Size0, Size1;
            public Color Color;
            public float Life, Age, Rot, Spin, Drag, Gravity;
            public bool Align, Held;
        }

        const int Max = 1500;
        const float Px = 100f;   // 100 px UI = 1 unit dunia (lihat UIKit)

        static Vfx instance;
        static Texture2D atlas;
        static Material sharedMaterial;
        readonly List<P> live = new();
        readonly UIVertex[] quad = new UIVertex[4];

        public static readonly Color Bronze = new Color32(226, 132, 66, 255);
        public static readonly Color Silver = new Color32(196, 212, 236, 255);
        public static readonly Color Gold = new Color32(255, 190, 40, 255);
        public static readonly Color Diamond = new Color32(110, 225, 255, 255);
        static readonly Color Fire = new Color32(255, 120, 30, 255);
        static readonly Color Dark = new Color32(255, 40, 60, 255);
        static readonly Color Curse = new Color32(170, 60, 255, 255);

        public static Vfx I
        {
            get
            {
                if (instance == null)
                {
                    var canvas = UIKit.Canvas("VFX");
                    canvas.GetComponent<Canvas>().sortingOrder = 1;
                    canvas.GetComponent<GraphicRaycaster>().enabled = false;
                    var go = new GameObject("Partikel", typeof(RectTransform), typeof(CanvasRenderer));
                    go.transform.SetParent(canvas, false);
                    instance = go.AddComponent<Vfx>();
                    instance.raycastTarget = false;
                }
                return instance;
            }
        }

        public override Texture mainTexture => atlas != null ? atlas : atlas = Resources.Load<Texture2D>("VFX/Atlas");
        public override Material defaultMaterial => sharedMaterial != null ? sharedMaterial
            : sharedMaterial = new Material(Resources.Load<Shader>("VFX/VfxAdditive"));

        public static Color ColorOf(CandyType t) => Color.Lerp(CandyView.Colors[(int)t], Color.white, 0.12f);
        public static Color ColorOf(MutationType m) => m switch
        {
            MutationType.Perak => Silver,
            MutationType.Emas => Gold,
            _ => Diamond
        };

        // ---------- Partikel ----------
        void Update()
        {
            if (live.Count == 0) return;
            float dt = Time.deltaTime;
            for (int i = live.Count - 1; i >= 0; i--)
            {
                var p = live[i];
                p.Age += dt;
                if (!p.Held && p.Age >= p.Life) { live[i] = live[^1]; live.RemoveAt(live.Count - 1); continue; }
                if (p.Age < 0) continue;
                p.Vel *= Mathf.Exp(-p.Drag * dt);
                p.Vel.y -= p.Gravity * dt;
                p.Pos += p.Vel * dt;
                p.Rot += p.Spin * dt;
            }
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            foreach (var p in live)
            {
                if (p.Age < 0) continue;   // masih menunggu giliran
                float k = p.Held ? 0f : p.Age / p.Life;
                var size = Vector2.Lerp(p.Size0, p.Size1, 1f - (1f - k) * (1f - k)) * (Px / 2f);
                var c = p.Color;
                c.a *= 1f - k * k;
                float rot = p.Align && p.Vel.sqrMagnitude > 0.0001f ? Mathf.Atan2(p.Vel.y, p.Vel.x) : p.Rot * Mathf.Deg2Rad;
                Vector2 right = new Vector2(Mathf.Cos(rot), Mathf.Sin(rot)) * size.x;
                Vector2 up = new Vector2(-Mathf.Sin(rot), Mathf.Cos(rot)) * size.y;
                Vector2 at = p.Pos * Px;
                const float cell = 0.25f, inset = 0.001f;
                float u = (int)p.Cell % 4 * cell, v = 1f - ((int)p.Cell / 4 + 1) * cell;
                Vertex(0, at - right - up, c, u + inset, v + inset);
                Vertex(1, at - right + up, c, u + inset, v + cell - inset);
                Vertex(2, at + right + up, c, u + cell - inset, v + cell - inset);
                Vertex(3, at + right - up, c, u + cell - inset, v + inset);
                vh.AddUIVertexQuad(quad);
            }
        }

        void Vertex(int i, Vector2 pos, Color c, float u, float v)
        {
            quad[i] = UIVertex.simpleVert;
            quad[i].position = pos;
            quad[i].color = c;
            quad[i].uv0 = new Vector2(u, v);
        }

        P Add(Fx cell, Vector2 pos, Color c, float size0, float size1, float life, float delay = 0f, float rot = 0f, float spin = 0f)
        {
            var p = new P
            {
                Cell = cell, Pos = pos, Color = c, Size0 = Vector2.one * size0, Size1 = Vector2.one * size1,
                Life = life, Age = -delay, Rot = rot, Spin = spin
            };
            if (live.Count < Max) live.Add(p);
            return p;
        }

        static Color A(Color c, float a) { c.a = a; return c; }
        static float Rnd(float a, float b) => Random.Range(a, b);
        static Vector2 Dir(float degrees) => new Vector2(Mathf.Cos(degrees * Mathf.Deg2Rad), Mathf.Sin(degrees * Mathf.Deg2Rad));

        void Sparks(Vector2 pos, Color c, int count, float speed, float size, float life, float gravity = 5f, float delay = 0f)
        {
            for (int i = 0; i < count; i++)
            {
                var p = Add(Fx.Comet, pos, c, 1f, 1f, life * Rnd(0.5f, 1f), delay);
                p.Vel = Dir(Rnd(0, 360)) * (speed * Rnd(0.35f, 1f));
                p.Drag = 2.5f;
                p.Gravity = gravity;
                p.Align = true;
                float s = size * Rnd(0.6f, 1.2f);
                p.Size0 = new Vector2(s * 2.6f, s);
                p.Size1 = new Vector2(s * 0.8f, s * 0.2f);
            }
        }

        void Shards(Vector2 pos, Color c, int count, float speed, float size, float life)
        {
            for (int i = 0; i < count; i++)
            {
                var p = Add(Fx.Shard, pos, c, size * Rnd(0.6f, 1.2f), size * 0.2f, life * Rnd(0.6f, 1f), 0f, Rnd(0, 360), Rnd(-500, 500));
                p.Vel = Dir(Rnd(0, 360)) * (speed * Rnd(0.4f, 1f));
                p.Drag = 1.5f;
                p.Gravity = 7f;
            }
        }

        /// <summary>Ikon kecil yang melayang naik, misalnya tanda tambah saat heal.</summary>
        void Rising(Fx cell, Vector2 pos, Vector2 area, Color c, int count, float size, float life)
        {
            for (int i = 0; i < count; i++)
            {
                var at = pos + new Vector2(Rnd(-area.x, area.x), Rnd(-area.y, area.y));
                var p = Add(cell, at, c, size * Rnd(0.6f, 1.1f), size * 0.5f, life * Rnd(0.7f, 1f), Rnd(0f, 0.25f));
                p.Vel = Vector2.up * Rnd(1f, 2.2f);
            }
        }

        void Line(Vector2 a, Vector2 b, Color c, float width, float life, float delay = 0f)
        {
            var d = b - a;
            var p = Add(Fx.Beam, (a + b) / 2f, c, 1f, 1f, life, delay, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
            p.Size0 = new Vector2(d.magnitude, width);
            p.Size1 = new Vector2(d.magnitude, width * 0.15f);
        }

        void Pillar(Vector2 foot, Color c, float width, float height, float life)
        {
            for (int i = 0; i < 2; i++)
            {
                var p = Add(Fx.Beam, foot + Vector2.up * height / 2f, A(c, i == 0 ? 0.8f : 1f), 1, 1, life, 0, 90);
                p.Size0 = new Vector2(height, width * (i == 0 ? 2.4f : 0.8f));
                p.Size1 = new Vector2(height, width * 0.1f);
            }
        }

        // ---------- Papan ----------
        /// <summary>Candy pecah: kilat, cincin, dan percikan sewarna candy. Candy bermutasi mendapat ledakan logam.</summary>
        public void Pop(Vector2 pos, Color c, MutationType mutation)
        {
            Add(Fx.Glow, pos, A(c, 0.8f), 1.5f, 0.5f, 0.22f);
            Add(Fx.Ring, pos, A(c, 0.7f), 0.4f, 1.5f, 0.3f);
            Sparks(pos, c, 5, 5f, 0.17f, 0.5f);
            Shards(pos, c, 2, 3.5f, 0.3f, 0.5f);
            if (mutation != MutationType.Normal) MetalBurst(pos, mutation);
        }

        public void MetalBurst(Vector2 pos, MutationType m)
        {
            var c = ColorOf(m);
            int tier = (int)m;
            Add(Fx.Rays, pos, c, 0.8f, 1.7f + 0.4f * tier, 0.4f, 0, Rnd(0, 360), 60);
            Add(Fx.Flare, pos, Color.white, 0.6f, 1.6f + 0.4f * tier, 0.35f);
            Sparks(pos, c, 5 * tier, 5f + tier, 0.18f, 0.7f, 3f);
            if (m == MutationType.Diamond) Shards(pos, c, 8, 5f, 0.4f, 0.8f);
        }

        /// <summary>Kilau kecil sesekali di candy Perak, Emas, dan Diamond.</summary>
        public void Glint(Vector2 pos, MutationType m)
        {
            var at = pos + new Vector2(Rnd(-0.5f, 0.5f), Rnd(0, 2) < 1 ? 0.5f : -0.5f);
            Add(Fx.Flare, at, ColorOf(m), 0.15f, 0.55f + 0.15f * (int)m, 0.45f, 0, 0, 90);
        }

        public void SpecialBorn(Vector2 pos, Color c)
        {
            Add(Fx.Circle, pos, c, 0.5f, 2.1f, 0.5f, 0, 0, 220);
            Add(Fx.Rays, pos, c, 1.6f, 0.6f, 0.35f, 0, 0, -200);
            Add(Fx.Flare, pos, Color.white, 0.4f, 1.8f, 0.35f);
        }

        public void RowBlast(Vector2 pos, float left, float right, Color c)
        {
            var a = new Vector2(left, pos.y);
            var b = new Vector2(right, pos.y);
            Line(a, b, c, 1.7f, 0.42f);
            Line(a, b, Color.white, 0.6f, 0.3f);
            Add(Fx.Ring, pos, c, 0.5f, 2.4f, 0.35f);
            for (int i = 0; i < 2; i++)
            {
                var p = Add(Fx.Comet, pos, c, 1, 1, 0.35f);
                p.Vel = Vector2.right * (i == 0 ? 16f : -16f);
                p.Align = true;
                p.Size0 = new Vector2(3f, 1.1f);
                p.Size1 = new Vector2(3f, 0.3f);
            }
            for (float x = left; x < right; x += 0.5f) Sparks(new Vector2(x, pos.y), c, 1, 4f, 0.17f, 0.5f);
        }

        public void BombBlast(Vector2 pos)
        {
            Add(Fx.Glow, pos, Fire, 1f, 5f, 0.3f);
            Add(Fx.Ring, pos, Gold, 0.6f, 5f, 0.45f);
            Add(Fx.Ring, pos, Fire, 0.4f, 3.8f, 0.5f, 0.06f);
            Add(Fx.Rays, pos, Fire, 1f, 4.5f, 0.35f, 0, Rnd(0, 360));
            for (int i = 0; i < 10; i++)
            {
                float a = i * 36 + Rnd(-14, 14);
                var p = Add(Fx.Smoke, pos, A(Fire, 0.9f), 1.1f, 2f, Rnd(0.4f, 0.7f), 0, Rnd(0, 360), Rnd(-120, 120));
                p.Vel = Dir(a) * Rnd(2f, 5f);
                p.Drag = 4f;
            }
            Sparks(pos, Gold, 22, 11f, 0.22f, 0.8f);
        }

        /// <summary>Color Bomb: lingkaran sihir lalu petir ke setiap candy yang kena.</summary>
        public void ColorBlast(Vector2 pos, List<Vector2> targets)
        {
            Add(Fx.Circle, pos, Curse, 1f, 4.5f, 0.6f, 0, 0, 260);
            Add(Fx.Dome, pos, Diamond, 0.5f, 2.6f, 0.45f);
            Add(Fx.Flare, pos, Color.white, 1f, 4f, 0.4f);
            for (int i = 0; i < targets.Count; i++)
            {
                if (targets.Count > 24 && i % 2 == 1) continue;   // seluruh papan: cukup separuhnya
                Bolt(pos, targets[i], Color.HSVToRGB(i * 0.13f % 1f, 0.6f, 1f), 0.4f);
            }
        }

        void Bolt(Vector2 a, Vector2 b, Color c, float life, float width = 0.42f)
        {
            var d = b - a;
            int n = Mathf.Clamp(Mathf.RoundToInt(d.magnitude / 0.45f), 2, 16);
            var side = new Vector2(-d.y, d.x).normalized;
            var prev = a;
            for (int i = 1; i <= n; i++)
            {
                var next = i == n ? b : a + d * ((float)i / n) + side * Rnd(-0.22f, 0.22f);
                Line(prev, next, c, width, life * Rnd(0.7f, 1f));
                prev = next;
            }
            Add(Fx.Glow, b, c, 1.3f, 0.4f, life);
        }

        // ---------- Proyektil ----------
        public enum Shot { Comet, Crystal, Orb, Dark }

        /// <summary>Terbang melengkung dari a ke b sambil meninggalkan ekor. Selesai tepat saat mengenai target.</summary>
        public IEnumerator Projectile(Vector2 a, Vector2 b, Color c, Shot shot, float time, float scale = 1f, float bend = 1f)
        {
            // Kilat saat ditembakkan.
            Add(Fx.Ring, a, c, 0.3f * scale, 1.6f * scale, 0.25f);
            Add(Fx.Rays, a, c, 0.6f * scale, 1.5f * scale, 0.2f);

            var d = b - a;
            var ctrl = (a + b) / 2f + new Vector2(-d.y, d.x).normalized * bend;
            float size = (shot == Shot.Orb ? 0.75f : 1.15f) * scale;
            var body = Add(shot == Shot.Orb ? Fx.Glow : Fx.Comet, a, c, size, size, 1f);
            body.Held = true;
            if (shot != Shot.Orb) body.Size0 = new Vector2(size * 2.4f, size);
            var core = Add(shot == Shot.Crystal ? Fx.Shard : shot == Shot.Orb ? Fx.Flare : Fx.Glow, a, Color.white, size * 0.55f, size, 1f);
            core.Held = true;
            if (shot == Shot.Crystal) core.Size0 = new Vector2(size * 0.7f, size * 1.4f);

            var last = a;
            float t = 0f, travelled = 0f;
            while (t < time)
            {
                t += Time.deltaTime;
                float k = Mathf.Clamp01(t / time);
                k = k * k * (1.6f - 0.6f * k);   // makin cepat menjelang target
                var pos = (1 - k) * (1 - k) * a + 2 * k * (1 - k) * ctrl + k * k * b;
                var move = pos - last;
                float angle = Mathf.Atan2(move.y, move.x) * Mathf.Rad2Deg;
                if (move.sqrMagnitude > 1e-6f)
                {
                    body.Rot = angle;
                    core.Rot = shot == Shot.Crystal ? angle - 90f : 0f;
                }
                // Jejak dipasang per jarak supaya sama rapatnya di semua frame rate.
                const float gap = 0.11f;
                float step = move.magnitude;
                for (float s = gap - travelled; s <= step; s += gap)
                    Trail(last + move * (s / step), move / step, angle, c, shot, scale);
                travelled = (travelled + step) % gap;
                body.Pos = core.Pos = pos;
                last = pos;
                yield return null;
            }
            body.Held = core.Held = false;
            body.Life = core.Life = 0f;
        }

        int trailIndex;

        void Trail(Vector2 pos, Vector2 dir, float angle, Color c, Shot shot, float scale)
        {
            var side = new Vector2(-dir.y, dir.x);
            trailIndex++;
            Add(Fx.Glow, pos, A(c, 0.5f), 0.75f * scale, 0.1f, 0.3f);
            if (shot == Shot.Crystal)
            {
                // Dua pita yang saling melilit.
                float w = Mathf.Sin(trailIndex * 0.8f) * 0.3f * scale;
                Add(Fx.Glow, pos + side * w, Diamond, 0.32f * scale, 0.05f, 0.4f);
                Add(Fx.Glow, pos - side * w, c, 0.32f * scale, 0.05f, 0.4f);
            }
            else if (shot != Shot.Orb)
            {
                var f = Add(Fx.Flame, pos, A(c, Rnd(0.15f, 0.5f)), 1f, 1f, Rnd(0.2f, 0.4f), 0, angle + Rnd(-10, 10));
                f.Size0 = new Vector2(1.9f, 0.9f) * scale;
                f.Size1 = new Vector2(0.5f, 0.15f) * scale;
            }
            if (trailIndex % 2 == 0)
            {
                var p = Add(shot == Shot.Orb ? Fx.Flare : Fx.Glow, pos, c, 0.24f * scale, 0.04f, Rnd(0.3f, 0.6f));
                p.Vel = side * Rnd(-1.6f, 1.6f) - dir * Rnd(0f, 1.5f);
            }
        }

        // ---------- Pertarungan ----------
        public void Impact(Vector2 pos, Color c, float scale)
        {
            Add(Fx.Glow, pos, c, 1f * scale, 3f * scale, 0.22f);
            Add(Fx.Ring, pos, c, 0.4f * scale, 2.8f * scale, 0.4f);
            Add(Fx.Rays, pos, c, 1.2f * scale, 3f * scale, 0.3f, 0, Rnd(0, 360));
            Add(Fx.Crescent, pos, Color.white, 1.4f * scale, 2.4f * scale, 0.28f, 0.03f, Rnd(-60, 60), 240);
            Sparks(pos, c, (int)(14 * scale), 9f * scale, 0.22f, 0.65f);
            Shards(pos, c, (int)(5 * scale), 6f, 0.4f, 0.6f);
        }

        public void EnemyDeath(Vector2 pos, bool big)
        {
            float s = big ? 1.6f : 1f;
            Add(Fx.Ring, pos, Gold, 0.5f, 4f * s, 0.55f);
            Add(Fx.Glow, pos, Curse, 3f * s, 1f, 0.5f);
            for (int i = 0; i < 12 * s; i++)
            {
                var p = Add(Fx.Smoke, pos + Random.insideUnitCircle * 0.8f * s, A(Curse, 0.8f), 0.9f, 1.8f, Rnd(0.5f, 0.9f), Rnd(0, 0.15f), Rnd(0, 360), 80);
                p.Vel = Vector2.up * Rnd(0.8f, 2.5f);
            }
            Sparks(pos, Gold, (int)(24 * s), 10f, 0.22f, 0.9f);
            Rising(Fx.Glow, pos, Vector2.one * 0.9f * s, Gold, (int)(12 * s), 0.25f, 1f);
        }

        public void PlayerHit(Vector2 pos, bool heavy)
        {
            float s = heavy ? 1.5f : 1f;
            Add(Fx.Claws, pos, Dark, 2f * s, 3f * s, 0.45f);
            Add(Fx.Glow, pos, Dark, 3f * s, 1.5f, 0.3f);
            Add(Fx.Ring, pos, Dark, 0.5f, 3f * s, 0.35f);
            Sparks(pos, Dark, (int)(16 * s), 9f, 0.22f, 0.6f);
        }

        /// <summary>Kubah perisai heksagon. blocked = menahan serangan (percikan terpental).</summary>
        public void Shield(Vector2 pos, Vector2 size, Color c, bool blocked)
        {
            var p = Add(Fx.Dome, pos, A(c, 0.6f), 1, 1, blocked ? 0.55f : 0.8f);
            p.Size0 = size * (blocked ? 1.08f : 0.6f);
            p.Size1 = size;
            var ring = Add(Fx.Ring, pos, A(c, 0.35f), 1, 1, 0.35f);
            ring.Size0 = size * 0.7f;
            ring.Size1 = size * 1.15f;
            if (!blocked) return;
            Add(Fx.Rays, pos + Vector2.up * size.y * 0.35f, c, 1f, 3f, 0.3f);
            Sparks(pos + Vector2.up * size.y * 0.35f, c, 18, 9f, 0.2f, 0.6f);
        }

        public void Heal(Vector2 pos, float width, Color c)
        {
            var p = Add(Fx.Circle, pos, A(c, 0.8f), 1, 1, 0.8f);
            p.Size0 = new Vector2(width * 0.4f, 0.7f);
            p.Size1 = new Vector2(width * 1.1f, 1.8f);
            Rising(Fx.Plus, pos, new Vector2(width * 0.45f, 0.2f), c, 10, 0.5f, 1f);
            Rising(Fx.Glow, pos, new Vector2(width * 0.45f, 0.2f), c, 10, 0.25f, 1f);
        }

        public void Buff(Vector2 pos, float width, Color c)
        {
            Rising(Fx.Chevron, pos, new Vector2(width * 0.42f, 0.3f), c, 8, 0.65f, 0.9f);
            Sparks(pos, c, 10, 5f, 0.18f, 0.6f, -4f);
            Add(Fx.Ring, pos, c, 0.5f, 2.5f, 0.4f);
        }

        /// <summary>Lingkaran sihir dan pilar cahaya: kitab, bangkit, dan pemanggilan.</summary>
        public void Summon(Vector2 pos, Color c, float scale)
        {
            Add(Fx.Circle, pos, c, 1f * scale, 3.6f * scale, 0.9f, 0, 0, 120);
            Add(Fx.Rays, pos, c, 1f * scale, 3.4f * scale, 0.5f);
            Pillar(pos + Vector2.down * scale, c, 1.2f * scale, 5f * scale, 0.7f);
            Rising(Fx.Flare, pos, Vector2.one * scale, c, 14, 0.45f, 1.1f);
        }

        public void CurseCell(Vector2 from, Vector2 cell, Color c)
        {
            Bolt(from, cell, c, 0.5f, 0.8f);
            Add(Fx.Smoke, cell, c, 0.8f, 1.8f, 0.6f, 0.05f, Rnd(0, 360), 90);
        }

        public void SealCell(Vector2 cell, Color c) => Add(Fx.Circle, cell, c, 1.9f, 1f, 0.7f, Rnd(0, 0.15f), 0, -200);

        public void Rage(Vector2 pos)
        {
            for (int i = 0; i < 3; i++) Add(Fx.Ring, pos, Dark, 0.5f, 6f, 0.7f, i * 0.12f);
            Add(Fx.Rays, pos, Dark, 2f, 6.5f, 0.8f, 0, 0, 70);
            Add(Fx.Circle, pos, Dark, 1f, 5f, 0.9f, 0, 0, -160);
            Rising(Fx.Flame, pos, Vector2.one, Fire, 10, 0.9f, 0.9f);
        }

        public void Combo(Vector2 pos, int chain)
        {
            var c = chain >= 4 ? Diamond : chain == 3 ? Gold : Silver;
            var p = Add(Fx.Beam, pos, A(c, 0.6f), 1, 1, 0.5f);
            p.Size0 = new Vector2(1.5f, 1.4f);
            p.Size1 = new Vector2(5.5f, 0.3f);
            Sparks(pos, c, 6 + 3 * chain, 6f + chain, 0.18f, 0.6f);
        }

        /// <summary>Bintang hasil: perunggu, perak, lalu emas.</summary>
        public void StarBurst(Vector2 pos, Color c, int tier)
        {
            Add(Fx.Star, pos, c, 3.2f, 1.5f, 0.3f);
            Add(Fx.Rays, pos, c, 1f, 3f + tier, 0.6f, 0, 0, 60);
            Add(Fx.Ring, pos, c, 0.8f, 3f + 0.5f * tier, 0.45f);
            Add(Fx.Flare, pos, Color.white, 1f, 3f, 0.4f);
            Sparks(pos, c, 12 + 8 * tier, 8f + tier, 0.22f, 0.9f);
        }

        /// <summary>Hujan percikan perunggu, perak, dan emas saat menang.</summary>
        public void Celebrate()
        {
            for (int i = 0; i < 70; i++)
            {
                var c = (i % 3) switch { 0 => Bronze, 1 => Silver, _ => Gold };
                var p = Add(i % 4 == 0 ? Fx.Star : Fx.Shard, new Vector2(Rnd(-8f, 8f), Rnd(5f, 6f)), c,
                    Rnd(0.25f, 0.5f), 0.2f, Rnd(2f, 3.2f), Rnd(0f, 1.6f), Rnd(0, 360), Rnd(-300, 300));
                p.Vel = new Vector2(Rnd(-0.8f, 0.8f), Rnd(-4.5f, -2.5f));
            }
        }
    }
}
