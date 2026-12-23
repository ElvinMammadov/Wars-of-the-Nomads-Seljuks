using System;
using UnityEngine;

namespace WarsOfTheNomads
{
    // The map's cities, towns and the camp as small 3D models standing on the relief, built by Tools/blender/settlement.py: a walled City for major
    // sites, a Town for the rest and the Camp of felt yurts. Each keeps a steady size on screen like a pin, and shows only when its pin does.
    // The pin button stays on top as the tap target and caption; its old icon is an empty spacer.
    internal sealed class MapSettlements
    {
        const float Screen = .024f, Selected = 1.12f, Lift = .9f, Squeeze = .804f;
        static readonly Vector2[] Around = { new Vector2(1, 1), new Vector2(-1, 1), new Vector2(1, -1), new Vector2(-1, -1), new Vector2(1, 0), new Vector2(-1, 0), new Vector2(0, 1), new Vector2(0, -1) };
        readonly MapPlace[] sites; readonly GameObject[] bodies; readonly float[] yaw, wide; readonly RealmTerrain terrain;

        public MapSettlements(RealmTerrain terrain, MapPlace[] sites)
        {
            this.terrain = terrain; this.sites = sites;
            bodies = new GameObject[sites.Length]; yaw = new float[sites.Length]; wide = new float[sites.Length];
            var city = Resources.Load<GameObject>("Settlements/City"); var town = Resources.Load<GameObject>("Settlements/Town"); var camp = Resources.Load<GameObject>("Settlements/Camp");
            for (int i = 0; i < sites.Length; i++)
            {
                var model = sites[i].IsCamp ? camp : sites[i].Major ? city : town;
                if (model == null) continue;
                // The imported model's root carries the FBX axis correction, so a holder takes the position, turn and scale instead.
                bodies[i] = new GameObject(sites[i].Name); bodies[i].transform.SetParent(terrain.World, false);
                UnityEngine.Object.Instantiate(model, bodies[i].transform, false);
                // A little variety from the name: towns turn by quarter turns, cities lean a few degrees, all differ slightly in width.
                int h = 0; foreach (char c in sites[i].Name) h = h * 31 + c; h &= 0x7fffffff;
                yaw[i] = sites[i].IsCamp ? 0 : sites[i].Major ? (h % 17 - 8) : h % 4 * 90 + (h / 7 % 9 - 4);
                wide[i] = .92f + h / 13 % 17 * .01f;
            }
        }

        // `where` gives a site's longitude and latitude; `shown` says whether its pin is showing; `shrink` is the pins' far-zoom reduction.
        public void Place(Func<int, (float lon, float lat)> where, Func<int, bool> shown, float distance, float shrink, int selected)
        {
            for (int i = 0; i < bodies.Length; i++)
            {
                if (bodies[i] == null) continue;
                bool show = shown(i); bodies[i].SetActive(show);
                if (!show) continue;
                var at = where(i); float size = distance * Screen * shrink * (i == selected ? Selected : 1);
                // Stand a little north of the point so the pin's caption, which hangs below it, stays clear of the model.
                // The plinth reaches below the base, so standing on the highest ground under the footprint keeps a model out of a hillside.
                var ground = terrain.Place(at.lon, at.lat); float reach = size * 1.1f;
                foreach (var d in Around) ground.y = Mathf.Max(ground.y, terrain.Place(at.lon + d.x * reach / Squeeze, at.lat + d.y * reach).y);
                bodies[i].transform.SetPositionAndRotation(ground + new Vector3(0, 0, size * Lift), Quaternion.Euler(0, yaw[i], 0));
                bodies[i].transform.localScale = new Vector3(size * wide[i], size, size);
            }
        }

        public void Dispose() { foreach (var b in bodies) if (b != null) UnityEngine.Object.Destroy(b); }
    }
}
