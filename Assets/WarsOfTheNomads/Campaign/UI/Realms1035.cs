using System.Collections.Generic;
using UnityEngine;

namespace WarsOfTheNomads
{
    // Who held what on about 1 May 1035 (AH 426), before the Seljuks crossed into Khurasan.
    // Each realm is a list of towns it held, and every town is a region with its own city. The map gives every
    // point of land to the region of the nearest town, so a region's edge is the midpoint to its neighbours.
    // That is an approximation: these states had no surveyed frontiers. Sources, rulers and confidence for every
    // entry are in docs/realms-1035.md.
    internal sealed class Realm
    {
        public readonly string Name; public readonly Color32 Tint, Edge; public readonly float Lon, Lat; public readonly bool Claimed;
        public Realm(string name, uint tint, uint edge, float lon, float lat, bool claimed = true)
        { Name = name; Tint = Rgb(tint); Edge = Rgb(edge); Lon = lon; Lat = lat; Claimed = claimed; }
        static Color32 Rgb(uint rgb) => new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);
        // "GHAZNAVID SULTANATE" → "Ghaznavid sultanate".
        public string Title => char.ToUpperInvariant(Name[0]) + Name.Substring(1).ToLowerInvariant();
    }

    // A town and the land around it. Wilderness anchors have no name and no city.
    internal sealed class Region
    {
        public readonly string Name, Trade; public readonly float Lon, Lat; public readonly int Realm, Stock; public readonly bool Major;
        public Region(string name, string trade, float lon, float lat, int realm, int stock, bool major)
        { Name = name; Trade = trade; Lon = lon; Lat = lat; Realm = realm; Stock = stock; Major = major; }
        public bool IsCity => Name != null;
    }

    internal static class Realms1035
    {
        public static readonly Realm[] All;
        public static readonly Region[] Regions;
        public static readonly int Seljuk;

        readonly struct Town
        {
            public readonly string Name, Trade; public readonly float Lon, Lat; public readonly int Stock;
            public Town(string name, float lon, float lat, string trade, int stock) { Name = name; Lon = lon; Lat = lat; Trade = trade; Stock = stock; }
        }
        // Towns given a trade and stock are the long-standing map sites; the rest get a plain market sized from the name.
        static Town T(string name, float lon, float lat) { int h = 0; foreach (char c in name) h = h * 31 + c; return new Town(name, lon, lat, null, 10 + (h & 0x7fffffff) % 20); }
        static Town T(string name, float lon, float lat, string trade, int stock) => new Town(name, lon, lat, trade, stock);

        static Realms1035()
        {
            var realms = new List<Realm>(); var regions = new List<Region>(); var names = new HashSet<string>();
            // The label sits at lon/lat. Border colours are chosen to differ from each other, not from the tints.
            void Add(string name, uint tint, uint edge, float lon, float lat, params Town[] towns)
            {
                realms.Add(new Realm(name, tint, edge, lon, lat));
                for (int i = 0; i < towns.Length; i++)
                {
                    var t = towns[i];
                    if (!names.Add(t.Name)) throw new System.InvalidOperationException("Duplicate region " + t.Name);
                    regions.Add(new Region(t.Name, t.Trade ?? "Local markets", t.Lon, t.Lat, realms.Count - 1, t.Stock, i == 0 || t.Trade != null));
                }
            }
            void Unruled(string name, float lon, float lat, params float[] points)
            {
                realms.Add(new Realm(name, 0, 0x3a2c22, lon, lat, false));
                for (int i = 0; i < points.Length; i += 2) regions.Add(new Region(null, null, points[i], points[i + 1], realms.Count - 1, 0, false));
            }

            // Mas'ud I. Direct rule in Khurasan; Rayy and occupied Isfahan under a governor;
            // Sistan, Ghur and Chaghaniyan as vassals. Nasa, Farava and Dihistan until late August 1035.
            Add("GHAZNAVID SULTANATE", 0x5f9460, 0x008856, 60.6f, 35.2f,
                T("Nishapur", 58.80f, 36.21f, "Pottery and textiles", 38), T("Tus", 59.57f, 36.45f), T("Sarakhs", 61.16f, 36.54f), T("Merv", 62.19f, 37.66f, "Irrigated farms", 34),
                T("Abivard", 59.40f, 37.40f), T("Nasa", 58.20f, 37.98f, "Grain market", 16), T("Farava", 56.28f, 39.00f), T("Dihistan", 54.25f, 38.27f),
                T("Herat", 62.20f, 34.35f, "Orchards and trade", 24), T("Balkh", 66.90f, 36.76f), T("Bust", 64.36f, 31.50f), T("Tirmidh", 67.27f, 37.22f),
                T("Marw al-Rudh", 63.30f, 35.60f), T("Amul on the Oxus", 63.57f, 39.09f), T("Bayhaq", 57.68f, 36.21f), T("Tabas", 56.93f, 33.60f),
                T("Qayen", 59.18f, 33.73f), T("Damghan", 54.34f, 36.17f), T("Semnan", 53.39f, 35.57f), T("Rayy", 51.44f, 35.59f, "Textiles", 29),
                T("Qazvin", 50.00f, 36.27f), T("Isfahan", 51.67f, 32.65f), T("Zaranj", 61.86f, 30.96f), T("Ghur", 64.50f, 34.40f), T("Chaghaniyan", 67.90f, 38.27f));
            // In revolt since 1034 under Harun b. Altuntash.
            Add("KHWARAZM", 0xa678ad, 0x875692, 60.2f, 41.9f,
                T("Gurganj", 59.15f, 42.32f), T("Kath", 60.75f, 41.69f), T("Hazarasp", 61.07f, 41.32f), T("Khiva", 60.36f, 41.38f));
            // 'Ali-Tegin's sons, in Bukhara and Samarkand; nothing held south of the Oxus.
            Add("QARAKHANIDS", 0x6f7fc0, 0x0067a5, 65.8f, 40.4f,
                T("Bukhara", 64.42f, 39.77f, "City markets", 32), T("Samarkand", 66.97f, 39.65f), T("Kish", 66.83f, 39.05f), T("Nasaf", 65.80f, 38.86f), T("Nur", 65.69f, 40.56f), T("Dizak", 67.84f, 40.12f));
            // Gurgan and Tabaristan, tributary to the Ghaznavids.
            Add("ZIYARIDS", 0x3f9a8c, 0x00a39b, 53.9f, 36.75f,
                T("Gurgan", 55.17f, 37.25f), T("Astarabad", 54.43f, 36.84f), T("Sari", 53.06f, 36.56f), T("Amul", 52.35f, 36.47f));
            // Jalal al-Dawla: little more than Baghdad and Wasit.
            Add("BUYIDS OF IRAQ", 0xc98a55, 0xf38400, 45.4f, 32.9f,
                T("Baghdad", 44.37f, 33.31f, "River trade", 60), T("Wasit", 46.30f, 32.19f));
            // Abu Kalijar: Fars, Khuzistan, Basra and Kerman.
            Add("BUYIDS OF FARS", 0xcf6a4c, 0xbe0032, 52.2f, 30.5f,
                T("Shiraz", 52.54f, 29.61f), T("Fasa", 53.69f, 28.94f), T("Ahvaz", 48.68f, 31.32f), T("Shushtar", 48.85f, 32.05f),
                T("Basra", 47.78f, 30.50f), T("Arrajan", 50.30f, 30.65f), T("Kerman", 57.08f, 30.28f), T("Zarand", 56.56f, 30.81f));
            // 'Ala' al-Dawla Muhammad, driven from Isfahan; Hamadan and Nihavand contested with the Ghaznavids.
            Add("KAKUYIDS", 0xd9b23f, 0xf3c300, 48.9f, 33.9f,
                T("Yazd", 54.37f, 31.90f), T("Shapur-Khwast", 48.36f, 33.49f), T("Hamadan", 48.51f, 34.80f, "Caravans", 21), T("Nihavand", 48.37f, 34.19f));
            Add("ANNAZIDS", 0x8a9a46, 0x8db600, 45.6f, 34.8f,
                T("Hulwan", 45.87f, 34.47f), T("Daquqa", 44.45f, 35.14f), T("Shahrazur", 45.80f, 35.30f), T("Bandanijin", 45.55f, 33.75f));
            // Hasanwayhid remnant and other Kurdish lords at Kermanshah and Dinavar.
            Add("KURDISH LORDS", 0x9c8c6a, 0x654522, 47.2f, 34.45f, T("Kermanshah", 47.07f, 34.31f), T("Dinavar", 47.40f, 34.58f));
            Add("MAZYADIDS", 0xb89a7a, 0xe68fac, 44.5f, 32.45f, T("al-Jami'ayn", 44.43f, 32.47f), T("al-Nil", 44.60f, 32.60f));
            Add("UQAYLIDS", 0x4f9fb0, 0x1e90ff, 42.6f, 35.6f,
                T("Mosul", 43.13f, 36.34f), T("Nisibis", 41.22f, 37.07f), T("Sinjar", 41.87f, 36.32f), T("Tikrit", 43.68f, 34.60f), T("Anbar", 43.72f, 33.38f));
            Add("MARWANIDS", 0xb0705a, 0x882d17, 41.0f, 37.75f,
                T("Amid", 40.21f, 37.91f), T("Mayyafariqin", 41.01f, 38.14f), T("Hisn Kayfa", 41.41f, 37.71f), T("Jazirat Ibn Umar", 42.19f, 37.33f), T("Akhlat", 42.48f, 38.75f));
            Add("NUMAYRIDS", 0xc7a35f, 0xc2b280, 39.0f, 36.4f, T("Harran", 39.03f, 36.86f), T("Raqqa", 39.01f, 35.95f), T("Saruj", 38.42f, 36.98f));
            // Michael IV. Vaspurakan since 1021, Edessa since 1031.
            Add("BYZANTINE EMPIRE", 0x8a5aa0, 0x604e97, 40.3f, 39.5f,
                T("Trebizond", 39.72f, 41.00f), T("Theodosiopolis", 41.27f, 39.90f), T("Manzikert", 42.54f, 39.14f), T("Van", 43.38f, 38.50f), T("Archesh", 43.36f, 39.03f), T("Berkri", 43.77f, 38.99f),
                T("Melitene", 38.31f, 38.35f), T("Edessa", 38.79f, 37.16f), T("Erzincan", 39.49f, 39.75f), T("Bayburt", 40.20f, 40.26f), T("Oltisi", 41.99f, 40.55f));
            // Ani, with Kars, Tashir-Dzoraget and Syunik.
            Add("ARMENIAN KINGDOMS", 0xb85c6c, 0xb3446c, 44.3f, 40.55f, T("Ani", 43.57f, 40.51f), T("Kars", 43.10f, 40.60f), T("Samshvilde", 44.50f, 41.36f), T("Kapan", 46.40f, 39.20f));
            // Bagrat IV at Kutaisi, without Tbilisi or Kakheti.
            Add("GEORGIA", 0x5c8fc4, 0xc2008a, 42.9f, 42.2f, T("Kutaisi", 42.70f, 42.27f), T("Uplistsikhe", 44.21f, 41.97f), T("Samtskhe", 42.98f, 41.64f), T("Tskhumi", 41.00f, 43.00f));
            Add("TBILISI", 0x9aa24f, 0x2b3d26, 44.8f, 41.62f, T("Tbilisi", 44.80f, 41.70f));
            Add("KAKHETI", 0x7fae7a, 0xf99379, 45.9f, 41.75f, T("Telavi", 45.47f, 41.92f), T("Hereti", 46.30f, 41.45f));
            // Ganja, and the cadet line at Dvin.
            Add("SHADDADIDS", 0xc08a3e, 0xdcd300, 46.6f, 40.45f, T("Ganja", 46.36f, 40.68f), T("Shamkir", 46.02f, 40.83f), T("Barda", 47.13f, 40.37f), T("Dvin", 44.58f, 40.00f));
            Add("SHIRVAN", 0x4aa39a, 0x1b2a6b, 48.6f, 40.35f, T("Shamakhi", 48.64f, 40.63f), T("Baylaqan", 47.60f, 39.77f), T("Baku", 49.87f, 40.40f));
            Add("DERBENT", 0xa5879f, 0x7f7f7f, 48.2f, 41.85f, T("Derbent", 48.29f, 42.06f));
            // Wahsudan b. Mamlan at Tabriz, with Oghuz auxiliaries since 1029.
            Add("RAWADIDS", 0xcc7a52, 0xf6a600, 46.9f, 38.1f,
                T("Tabriz", 46.29f, 38.08f), T("Maragha", 46.24f, 37.39f), T("Ardabil", 48.29f, 38.25f), T("Khoy", 44.95f, 38.55f), T("Salmas", 44.77f, 38.20f));
            Add("HADHBANI KURDS", 0x8f9f6a, 0x4cbb17, 45.1f, 37.3f, T("Urmia", 45.07f, 37.55f), T("Ushnu", 45.10f, 37.04f));
            // Tarum, tributary to the Ghaznavids.
            Add("SALLARIDS", 0x7d8fb5, 0x7b68ee, 48.95f, 36.75f, T("Sarjahan", 48.90f, 36.50f), T("Shamiran", 49.00f, 36.80f));
            // The player's following starts with no region; its label rides the middle of what it takes.
            Add("SELJUK FOLLOWING", 0x4fd8e6, 0x00e5ff, 55.9f, 39.0f);
            Seljuk = realms.Count - 1;

            // Land no state ruled: nomad steppe and desert. Left untinted.
            Unruled("TURKMEN AND OGHUZ STEPPE", 56.2f, 41.2f, 54.5f, 39.7f, 57.5f, 40.4f, 55.5f, 41.5f, 56.0f, 42.6f, 53.0f, 42.5f);
            Unruled("KARAKUM", 60.3f, 39.9f, 60.0f, 39.9f, 61.6f, 40.3f, 59.0f, 39.3f);
            Unruled("KIPCHAK STEPPE", 64.5f, 42.4f, 63.0f, 42.3f, 65.5f, 42.5f, 67.5f, 42.3f);
            Unruled("GREAT KAVIR", 54.8f, 34.3f, 54.5f, 34.4f, 56.0f, 34.0f, 53.2f, 34.2f);
            Unruled("LUT", 58.6f, 31.6f, 58.6f, 31.3f, 59.3f, 30.3f, 58.4f, 32.4f);
            Unruled("SYRIAN DESERT", 40.6f, 32.4f, 41.0f, 31.0f, 39.5f, 32.5f, 42.5f, 30.3f, 39.2f, 34.0f, 41.5f, 33.0f);

            All = realms.ToArray(); Regions = regions.ToArray();
        }
    }
}
