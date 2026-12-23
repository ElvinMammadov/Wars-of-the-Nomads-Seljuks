using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace WarsOfTheNomads
{
    // A named commander on the regional map: a rigged 3D figure with a name tag, at a city or the camp (by place name) or at a point on the land.
    // Who they are and the sources are in docs/seljuk-dynasty-and-leaders.md; the model is built by Tools/blender/commander.py.
    internal sealed class Leader
    {
        public readonly string Name, Title, Model; public readonly float Lon, Lat; public readonly (string label, string text)[] Facts;
        // The place they stand at, by name; null means the fixed Lon and Lat. Moving a leader changes this.
        public string Place;
        public Leader(string name, string title, string model, string place, params (string, string)[] facts) { Name = name; Title = title; Model = model; Place = place; Facts = facts; }
        public Leader(string name, string title, string model, float lon, float lat, params (string, string)[] facts) { Name = name; Title = title; Model = model; Lon = lon; Lat = lat; Facts = facts; }
    }

    internal static class Leaders1035
    {
        // Tughril rides with the following, so his figure starts beside the camp. Senior leaders come first. Facts follow docs/seljuk-dynasty-and-leaders.md.
        public static readonly Leader[] All =
        {
            new Leader("Tughril Beg", "Seljuk chief, later sultan", "Commander_Tughril", "Seljuk camp",
                ("Born", "About 990, so about 45 in 1035 (sources differ by years)."),
                ("Family", "Son of Mikail and grandson of Seljuk. Brother of Chaghri Beg, half-brother of Ibrahim Yinal. He had no children."),
                ("In 1035", "Co-leader of the Seljuk Turkmen with Chaghri and their uncle Musa Yabghu, camped on the Khwarazm frontier."),
                ("Later", "Takes Nishapur in 1038 and is crowned sultan; defeats the Ghaznavids at Dandanaqan in 1040; enters Baghdad in 1055; dies in 1063."),
                ("On the model", "The dress and the horsetail standard are artistic choices, not documented 1035 clothing."))
        };
    }

    // The figures live in the relief's world so the relief camera draws them; each keeps a steady size on screen. Placement and touch follow docs/map-leaders.md:
    // a leader stands beside its place and clear of every showing pin and every leader before it; a tap selects, a hold opens details.
    internal sealed class MapLeaders
    {
        const float Screen = .026f, Detail = 2.6f, Yaw = 145f, Height = 2.3f, Squeeze = .804f, Speed = 5f;
        // Eight directions, three distances, nearest first, in units of the figure's size. x is east, y is north.
        static readonly Vector2[] Spots = BuildSpots();
        readonly Leader[] leaders; readonly GameObject[] figures, rings; readonly Animator[] animators; readonly Label[] tags; readonly VisualElement[] hits; readonly int[] choice; readonly Vector2[] at; readonly bool[] moving, placed;
        readonly RealmTerrain terrain; readonly Func<Vector3, Vector2> project;
        readonly List<(Vector2 at, Vector2 half)> taken = new List<(Vector2, Vector2)>();
        readonly Mesh ring; readonly Material paint;
        public Action<int> Tapped, Held;
        public int Selected { get; private set; } = -1;
        public int Focused { get; private set; } = -1;
        // True while any leader is walking, so the map keeps redrawing.
        public bool Busy { get; private set; }

        static Vector2[] BuildSpots()
        {
            var list = new List<Vector2>(); float[] reach = { 1.9f, 2.9f, 4.0f };
            foreach (float r in reach) for (int k = 0; k < 8; k++) { float a = k * Mathf.PI / 4; list.Add(new Vector2(Mathf.Cos(a), Mathf.Sin(a) * .6f) * r); }
            return list.ToArray();
        }

        public MapLeaders(RealmTerrain terrain, VisualElement board, Leader[] leaders, Func<Vector3, Vector2> project)
        {
            this.terrain = terrain; this.leaders = leaders; this.project = project;
            int n = leaders.Length;
            figures = new GameObject[n]; rings = new GameObject[n]; animators = new Animator[n]; tags = new Label[n]; hits = new VisualElement[n]; choice = new int[n]; at = new Vector2[n]; moving = new bool[n]; placed = new bool[n];
            ring = Ring(); paint = new Material(Resources.Load<Shader>("ValleyPaint"));
            for (int i = 0; i < n; i++)
            {
                choice[i] = -1;
                var model = Resources.Load<GameObject>(leaders[i].Model);
                if (model != null)
                {
                    figures[i] = UnityEngine.Object.Instantiate(model, terrain.World); figures[i].name = leaders[i].Name; animators[i] = figures[i].GetComponent<Animator>();
                    rings[i] = new GameObject("Selection ring"); rings[i].transform.SetParent(figures[i].transform, false); rings[i].transform.localPosition = new Vector3(0, .18f, .2f);
                    rings[i].AddComponent<MeshFilter>().sharedMesh = ring; var r = rings[i].AddComponent<MeshRenderer>(); r.sharedMaterial = paint; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
                    rings[i].SetActive(false);
                }
                var tag = new Label(leaders[i].Name); tag.AddToClassList("atlas-leader"); tag.pickingMode = PickingMode.Ignore; board.Add(tag); tags[i] = tag;
                var hit = new VisualElement(); hit.AddToClassList("atlas-leader-hit"); board.Add(hit); hits[i] = hit; Bind(hit, i);
            }
        }

        // A thin gold ring, shown only around the selected leader; the figure itself carries no base.
        static Mesh Ring()
        {
            const int n = 28; const float inner = 1.05f, outer = 1.2f;
            Color32 gold = new Color32(0xe6, 0xc6, 0x78, 255);
            var v = new List<Vector3>(); var c = new List<Color32>(); var t = new List<int>();
            for (int k = 0; k < n; k++) { float a = k * 2 * Mathf.PI / n; var d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)); v.Add(d * inner); v.Add(d * outer); c.Add(gold); c.Add(gold); }
            for (int k = 0; k < n; k++) { int j = (k + 1) % n; t.AddRange(new[] { 2 * k, 2 * k + 1, 2 * j + 1, 2 * k, 2 * j + 1, 2 * j }); }
            var up = new Vector3[v.Count]; for (int k = 0; k < up.Length; k++) up[k] = Vector3.up;
            var mesh = new Mesh { name = "Leader ring" }; mesh.SetVertices(v); mesh.SetNormals(up); mesh.SetColors(c); mesh.SetTriangles(t, 0); mesh.RecalculateBounds();
            return mesh;
        }

        // A tap selects; a hold of half a second opens details. Moving the finger more than a few points cancels both, so the map can still be panned.
        void Bind(VisualElement hit, int i)
        {
            int active = -1; Vector2 down = default; IVisualElementScheduledItem timer = null;
            void Cancel() { timer?.Pause(); active = -1; }
            hit.RegisterCallback<PointerDownEvent>(e => { if (e.button != 0 || active != -1) return; active = e.pointerId; down = e.position; timer = hit.schedule.Execute(() => { if (active != -1) { Cancel(); Held?.Invoke(i); } }).StartingIn(500); e.StopPropagation(); });
            hit.RegisterCallback<PointerMoveEvent>(e => { if (e.pointerId == active && Vector2.Distance(down, e.position) > 9) Cancel(); });
            hit.RegisterCallback<PointerUpEvent>(e => { if (e.pointerId != active) return; Cancel(); Tapped?.Invoke(i); e.StopPropagation(); });
            hit.RegisterCallback<PointerCancelEvent>(e => Cancel()); hit.RegisterCallback<PointerCaptureOutEvent>(e => Cancel()); hit.RegisterCallback<PointerLeaveEvent>(e => Cancel());
        }

        public void Select(int i) { Selected = i; Restyle(); terrain.Moved = true; }
        public void Deselect() { if (Selected != -1) Select(-1); }
        public void Focus(int i) { Focused = i; Selected = i; Restyle(); terrain.Moved = true; }
        public void Unfocus() { Focused = -1; Selected = -1; Restyle(); terrain.Moved = true; }

        void Restyle()
        {
            for (int i = 0; i < leaders.Length; i++)
            {
                bool on = i == Selected || i == Focused;
                tags[i].EnableInClassList("atlas-leader-active", on);
                tags[i].text = i == Selected && Focused != i ? leaders[i].Name + "  ·  tap a place to send" : leaders[i].Name;
                if (rings[i] != null) rings[i].SetActive(on && placed[i]);
            }
        }

        // Where the focused figure stands at a given camera distance, for centring the map on it.
        public Vector3 Standing(int i, float distance) => At(at[i].x, at[i].y, distance * Screen * Detail, Spots[0]);

        // `where` gives a leader's longitude and latitude, or known=false when the place is unknown. `pins` are the showing pins' screen boxes (centre, half size).
        public void Place(Func<Leader, (bool known, float lon, float lat)> where, float distance, IReadOnlyList<(Vector2 at, Vector2 half)> pins)
        {
            taken.Clear(); taken.AddRange(pins); bool busy = false;
            for (int i = 0; i < leaders.Length; i++)
            {
                var spot = where(leaders[i]); bool show = spot.known && figures[i] != null;
                tags[i].style.display = hits[i].style.display = show ? DisplayStyle.Flex : DisplayStyle.None;
                if (figures[i] != null) figures[i].SetActive(show);
                placed[i] = show; if (rings[i] != null) rings[i].SetActive(show && (i == Selected || i == Focused));
                if (!show) continue;
                // Walk to the target at a steady pace, facing the way of travel.
                var target = new Vector2(spot.lon, spot.lat);
                if (at[i] == Vector2.zero) at[i] = target;
                var step = target - at[i]; bool walk = step.sqrMagnitude > 1e-6f; float yaw = Yaw;
                if (walk) { at[i] = Vector2.MoveTowards(at[i], target, Speed * Time.unscaledDeltaTime); yaw = Mathf.Atan2(step.x * Squeeze, step.y) * Mathf.Rad2Deg; busy = true; }
                if (walk != moving[i] && animators[i] != null) animators[i].Play(walk ? "Gallop" : "Idle");
                moving[i] = walk;
                bool focused = i == Focused; float size = distance * Screen * (focused ? Detail : 1);
                // Keep the last clear spot; otherwise take the nearest clear one, or the farthest if none is. A walking or focused leader keeps what it has.
                int pick = focused || walk ? Mathf.Max(choice[i], 0) : choice[i];
                if (focused) pick = 0;
                else if (!walk && (pick < 0 || !Clear(at[i], size, Spots[pick], out _)))
                {
                    pick = Spots.Length - 1;
                    for (int k = 0; k < Spots.Length; k++) if (Clear(at[i], size, Spots[k], out _)) { pick = k; break; }
                    choice[i] = pick;
                }
                Clear(at[i], size, Spots[pick], out var box);
                taken.Add(box);
                var pos = At(at[i].x, at[i].y, size, Spots[pick]);
                figures[i].transform.SetPositionAndRotation(pos, Quaternion.Euler(0, yaw, 0)); figures[i].transform.localScale = Vector3.one * size;
                var head = project(pos + Vector3.up * size * Height); tags[i].style.left = head.x; tags[i].style.top = head.y;
                var h = hits[i].style; h.left = box.at.x - box.half.x; h.top = box.at.y - box.half.y; h.width = box.half.x * 2; h.height = box.half.y * 2;
            }
            Busy = busy;
        }

        // Standing point for a spot offset from the place, on the relief.
        Vector3 At(float lon, float lat, float size, Vector2 offset) => terrain.Place(lon + offset.x * size / Squeeze, lat + offset.y * size);

        // The figure's screen box, name tag included, and whether it is clear of everything already taken.
        bool Clear(Vector2 place, float size, Vector2 offset, out (Vector2 at, Vector2 half) box)
        {
            var pos = At(place.x, place.y, size, offset); var foot = project(pos); var head = project(pos + Vector3.up * size * Height);
            float tall = Mathf.Abs(foot.y - head.y), top = Mathf.Min(head.y, foot.y) - 26, bottom = Mathf.Max(head.y, foot.y) + tall * .3f, wide = Mathf.Max(tall * .7f, 60);
            box = (new Vector2(foot.x, (top + bottom) * .5f), new Vector2(wide, (bottom - top) * .5f));
            foreach (var other in taken)
                if (Mathf.Abs(box.at.x - other.at.x) < box.half.x + other.half.x && Mathf.Abs(box.at.y - other.at.y) < box.half.y + other.half.y) return false;
            return true;
        }

        public void Dispose()
        {
            foreach (var f in figures) if (f != null) UnityEngine.Object.Destroy(f);
            UnityEngine.Object.Destroy(ring); UnityEngine.Object.Destroy(paint);
        }
    }
}
