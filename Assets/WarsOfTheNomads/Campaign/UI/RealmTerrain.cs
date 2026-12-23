using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UIElements;

namespace WarsOfTheNomads
{
    // The regional map as real relief. The mesh only carries shape: its heights come from KhorasanRelief.bytes. Ground colour, snow,
    // woodland and relief shading are baked per pixel into KhorasanGround.png by Tools/build_relief.py from public elevation data
    // and NASA Blue Marble imagery. Realm tints and borders are painted over that texture once, on the GPU, from the holdings.
    // One world unit is one degree of latitude; longitude is squeezed for the map's middle latitude; heights are exaggerated.
    internal sealed class RealmTerrain
    {
        public const float Lon0 = 38f, Lon1 = 68f, Lat0 = 29.5f, Lat1 = 43f;
        const float Squeeze = .804f, Lift = 20f / 111000f, Pitch = 55f, Near = 4.5f, Far = 14f, Skirt = .6f;
        const short Water = short.MinValue;
        const int MaxHoldings = 192, MaxRealms = 64; // Match RealmCompose.shader.
        readonly GameObject world; readonly Camera cam; readonly Mesh mesh, woods; readonly Material mat, paint, compose; readonly RenderTexture albedo;
        readonly Texture ground; readonly Realm[] realms; readonly Region[] regions;
        readonly int w, h; readonly short[] metres;
        Vector3 focus; float distance = 11f;
        // How far the camera stands off: pins use it to decide how much to show.
        public float Distance => distance;
        public bool Moved { get; set; } = true;
        public Transform World => world.transform;
        static float Width => (Lon1 - Lon0) * Squeeze;
        static float Depth => Lat1 - Lat0;

        // Every point of land belongs to the region of its nearest town. Regions are edged with a thin line; each country is edged
        // with a heavier line in its own colour and a band of its tint that fades inland. Unruled land carries no colour.
        public RealmTerrain(Realm[] realms, Region[] regions, int[] owners)
        {
            this.realms = realms; this.regions = regions;
            var data = Resources.Load<TextAsset>("KhorasanRelief").bytes;
            w = BitConverter.ToInt32(data, 0); h = BitConverter.ToInt32(data, 4);
            metres = new short[w * h];
            Buffer.BlockCopy(data, 8, metres, 0, metres.Length * 2);
            int woodland = 8 + metres.Length * 2;
            var trees = new ValleyMesh(); var random = new System.Random(1035);

            world = new GameObject("Regional relief");
            var vertices = new Vector3[w * h]; var uvs = new Vector2[w * h]; var normals = new Vector3[w * h];
            float dx = Width / (w - 1), dz = Depth / (h - 1);
            for (int j = 0; j < h; j++)
            for (int i = 0; i < w; i++)
            {
                int k = j * w + i;
                vertices[k] = new Vector3(i * dx, Land(i, j) * Lift + .004f, j * dz);
                uvs[k] = new Vector2(i / (w - 1f), j / (h - 1f));
                normals[k] = Vector3.up; // Shading is baked into the texture.
                if (data[woodland + k] == 0) continue;
                float ox = ((float)random.NextDouble() - .5f) * dx, oz = ((float)random.NextDouble() - .5f) * dz, size = .7f + (float)random.NextDouble() * .6f;
                var foot = vertices[k] + new Vector3(ox, -.004f, oz); var top = foot + Vector3.up * .05f * size; float wide = .019f * size;
                Vector3 e = foot + new Vector3(wide, 0, -wide * .6f), wst = foot + new Vector3(-wide, 0, -wide * .6f), nth = foot + new Vector3(0, 0, wide);
                uint lit = random.Next(2) == 0 ? 0x4f7440u : 0x5a7f47u;
                trees.Triangle(wst, top, e, lit); trees.Triangle(wst, nth, top, 0x628a4eu); trees.Triangle(nth, e, top, 0x35522du);
            }
            var triangles = new int[(w - 1) * (h - 1) * 6];
            for (int j = 0, t = 0; j < h - 1; j++)
            for (int i = 0; i < w - 1; i++)
            {
                int a = j * w + i, b = a + w;
                triangles[t++] = a; triangles[t++] = b; triangles[t++] = b + 1;
                triangles[t++] = a; triangles[t++] = b + 1; triangles[t++] = a + 1;
            }
            mesh = new Mesh { name = "Regional relief", indexFormat = IndexFormat.UInt32 };
            mesh.SetVertices(vertices); mesh.SetNormals(normals); mesh.SetUVs(0, uvs); mesh.SetTriangles(triangles, 0); mesh.RecalculateBounds();
            ground = Resources.Load<Texture2D>("KhorasanGround");
            if (regions.Length > MaxHoldings || realms.Length > MaxRealms) throw new InvalidOperationException("Too many regions or realms for RealmCompose.");
            compose = new Material(Resources.Load<Shader>("RealmCompose"));
            var tints = new Vector4[MaxRealms]; var edges = new Vector4[MaxRealms];
            for (int n = 0; n < realms.Length; n++) { Color32 t = realms[n].Tint, e = realms[n].Edge; tints[n] = new Vector4(t.r / 255f, t.g / 255f, t.b / 255f, 1); edges[n] = new Vector4(e.r / 255f, e.g / 255f, e.b / 255f, 1); }
            compose.SetVectorArray("_Tints", tints); compose.SetVectorArray("_Edges", edges); compose.SetFloat("_Count", regions.Length); compose.SetVector("_World", new Vector4(Width, Depth, 0, 0));
            albedo = new RenderTexture(ground.width, ground.height, 0, RenderTextureFormat.ARGB32)
            { useMipMap = true, autoGenerateMips = false, filterMode = FilterMode.Trilinear, anisoLevel = 4, wrapMode = TextureWrapMode.Clamp, name = "Regional ground" };
            albedo.Create();
            SetOwners(owners);
            paint = new Material(Resources.Load<Shader>("RealmRelief")) { mainTexture = albedo };
            world.AddComponent<MeshFilter>().sharedMesh = mesh;
            world.AddComponent<MeshRenderer>().sharedMaterial = paint;

            mat = new Material(Resources.Load<Shader>("ValleyPaint"));
            var owned = new System.Collections.Generic.List<Mesh>();
            trees.Bake(world.transform, "Woodland", mat, owned); woods = owned[0];
            var up = new Vector3[woods.vertexCount]; for (int k = 0; k < up.Length; k++) up[k] = Vector3.up; woods.SetNormals(up); // Tones are baked.

            var view = new GameObject("Relief camera"); view.transform.SetParent(world.transform, false);
            cam = view.AddComponent<Camera>();
            cam.depth = 10; cam.fieldOfView = 30; cam.nearClipPlane = .3f; cam.farClipPlane = 80;
            cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color32(23, 59, 62, 255);
            cam.transform.rotation = Quaternion.Euler(Pitch, 0, 0);
            focus = Place(57.5f, 37.5f); focus.y = 0; Pose();
        }

        // Paints tints and borders over the baked ground in one GPU pass, then keeps mips so the tilted view stays smooth.
        // Cheap enough to run again whenever a region changes hands. Owners are realm indices, one per region.
        public void SetOwners(int[] owners)
        {
            var spots = new Vector4[MaxHoldings];
            for (int n = 0; n < regions.Length; n++)
                spots[n] = new Vector4((regions[n].Lon - Lon0) * Squeeze, regions[n].Lat - Lat0, realms[owners[n]].Claimed ? owners[n] : -1, 0);
            compose.SetVectorArray("_Spots", spots);
            Graphics.Blit(ground, albedo, compose);
            albedo.GenerateMips();
        }

        float Land(int i, int j) { short m = metres[Mathf.Clamp(j, 0, h - 1) * w + Mathf.Clamp(i, 0, w - 1)]; return m == Water ? 0 : m; }
        // World position of a place, standing on the relief.
        public Vector3 Place(float lon, float lat)
        {
            float fx = Mathf.Clamp01((lon - Lon0) / (Lon1 - Lon0)) * (w - 1), fz = Mathf.Clamp01((lat - Lat0) / Depth) * (h - 1);
            int i = Mathf.Min((int)fx, w - 2), j = Mathf.Min((int)fz, h - 2); float u = fx - i, v = fz - j;
            float m = Mathf.Lerp(Mathf.Lerp(Land(i, j), Land(i + 1, j), u), Mathf.Lerp(Land(i, j + 1), Land(i + 1, j + 1), u), v);
            return new Vector3((lon - Lon0) * Squeeze, m * Lift, lat - Lat0);
        }
        static Rect Full(VisualElement e) => e.panel.visualTree.worldBound;
        public Vector2 PanelPoint(VisualElement e, Vector3 point)
        {
            var full = Full(e); var v = cam.WorldToViewportPoint(point);
            return new Vector2(full.xMin + v.x * full.width, full.yMin + (1 - v.y) * full.height);
        }
        Vector3 Ground(VisualElement e, Vector2 panel)
        {
            var full = Full(e);
            var ray = cam.ViewportPointToRay(new Vector3((panel.x - full.xMin) / full.width, 1 - (panel.y - full.yMin) / full.height, 0));
            return ray.GetPoint((.15f - ray.origin.y) / ray.direction.y);
        }
        public void Pan(VisualElement e, Vector2 from, Vector2 to) { focus += Ground(e, from) - Ground(e, to); Pose(); }
        // Centre the view on a point at a given camera distance.
        public void Focus(Vector3 point, float from) { distance = Mathf.Clamp(from, Near, Far); focus = new Vector3(point.x, 0, point.z); Pose(); }
        public void Zoom(float factor) { distance = Mathf.Clamp(distance * factor, Near, Far); Pose(); }
        void Pose()
        {
            // Keep the whole view on the land; Skirt keeps the raised southern edge's underside out of sight. The tilted camera sees further ahead than behind,
            // and widest along its far edge, so each limit comes from the matching edge ray.
            float pitch = Pitch * Mathf.Deg2Rad, half = cam.fieldOfView * .5f * Mathf.Deg2Rad, rise = Mathf.Sin(pitch);
            float ahead = distance * (rise / Mathf.Tan(pitch - half) - Mathf.Cos(pitch)), behind = distance * (Mathf.Cos(pitch) - rise / Mathf.Tan(pitch + half)) + Skirt;
            float side = Mathf.Min(Width * .5f, distance * rise / Mathf.Sin(pitch - half) * Mathf.Tan(half) * cam.aspect + Skirt * .5f);
            focus = new Vector3(Mathf.Clamp(focus.x, side, Width - side), 0, Mathf.Clamp(focus.z, behind, Mathf.Max(behind, Depth - ahead)));
            cam.transform.position = focus - cam.transform.forward * distance; Moved = true;
        }
        public void Show() { world.SetActive(true); Pose(); }
        public void Hide() => world.SetActive(false);
        public void Dispose() { UnityEngine.Object.Destroy(mesh); UnityEngine.Object.Destroy(woods); UnityEngine.Object.Destroy(mat); UnityEngine.Object.Destroy(paint); UnityEngine.Object.Destroy(compose); albedo.Release(); UnityEngine.Object.Destroy(albedo); UnityEngine.Object.Destroy(world); }
    }
}
