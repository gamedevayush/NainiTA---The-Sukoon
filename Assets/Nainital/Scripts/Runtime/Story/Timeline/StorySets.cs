using UnityEngine;

namespace Nainital
{
    /// <summary>The meshes and lights of the story's built sets (StorySet): atlas colours, faces turned inwards.</summary>
    public static class StorySets
    {
        /// <summary>The atlas material: the game's (set when it runs), in the editor the generated asset.</summary>
        public static Material AtlasMat
        {
            get
            {
                if (GameAssets.AtlasMaterial) return GameAssets.AtlasMaterial;
#if UNITY_EDITOR
                return UnityEditor.AssetDatabase.LoadAssetAtPath<Material>("Assets/Nainital/Generated/Materials/M_Atlas.mat");
#else
                return null;
#endif
            }
        }

        static GameObject Mesh(Transform parent, string name, MeshBuilder mb, UnityEngine.Rendering.ShadowCastingMode shadows)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mb.ToMesh(name);
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = AtlasMat;
            mr.shadowCastingMode = shadows;
            return go;
        }

        static Light Lamp(Transform parent, string name, Vector3 local, float range, float intensity, Color c)
        {
            var g = new GameObject(name);
            g.transform.SetParent(parent, false);
            g.transform.localPosition = local;
            var l = g.AddComponent<Light>();
            l.type = LightType.Point; l.range = range; l.intensity = intensity; l.color = c; l.shadows = LightShadows.None;
            return l;
        }

        /// <summary>A ward room 5.2 x 6.4 x 3 m: green walls with a band, a frosted bright window, the bed with its sheet and
        /// pillow, a drip stand, a monitor with its green screen, a blue curtain on a rail, the door; a tube light and fills.</summary>
        public static void HospitalRoom(Transform root)
        {
            var mb = new MeshBuilder();
            Vector2 wall = Atlas.SolidUV(Pal.ShirtWhite), floor = Atlas.SolidUV(Pal.StoneGrey), green = Atlas.SolidUV(Pal.JacketGreen),
                    blue = Atlas.SolidUV(Pal.JacketBlue), steel = Atlas.ExtraUV(Px.Chrome), glow = Atlas.SolidUV(Pal.WindowGlow), dark = Atlas.SolidUV(Pal.IronBlack);
            float hx = 2.6f, hz = 3.2f, h = 3.0f;
            mb.Quad(new Vector3(-hx, 0f, -hz), new Vector3(hx, 0f, -hz), new Vector3(hx, 0f, hz), new Vector3(-hx, 0f, hz), floor, Vector3.up);
            mb.Quad(new Vector3(-hx, h, hz), new Vector3(hx, h, hz), new Vector3(hx, h, -hz), new Vector3(-hx, h, -hz), wall, Vector3.down);
            mb.Quad(new Vector3(-hx, 0f, hz), new Vector3(-hx, 0f, -hz), new Vector3(-hx, h, -hz), new Vector3(-hx, h, hz), green, Vector3.right);
            mb.Quad(new Vector3(hx, 0f, -hz), new Vector3(hx, 0f, hz), new Vector3(hx, h, hz), new Vector3(hx, h, -hz), green, Vector3.left);
            mb.Quad(new Vector3(hx, 0f, hz), new Vector3(-hx, 0f, hz), new Vector3(-hx, h, hz), new Vector3(hx, h, hz), wall, Vector3.back);
            mb.Quad(new Vector3(-hx, 0f, -hz), new Vector3(-hx, h, -hz), new Vector3(hx, h, -hz), new Vector3(hx, 0f, -hz), wall, Vector3.forward);
            mb.Box(new Vector3(0f, 1.0f, -hz + 0.01f), new Vector3(2 * hx, 0.12f, 0.02f), green);
            mb.Box(new Vector3(hx - 0.02f, 1.7f, -0.2f), new Vector3(0.03f, 1.3f, 1.8f), glow);
            mb.Box(new Vector3(hx - 0.04f, 1.7f, -0.2f), new Vector3(0.05f, 1.42f, 0.08f), dark);
            mb.Box(new Vector3(0.9f, 1.05f, hz - 0.03f), new Vector3(1.0f, 2.1f, 0.05f), Atlas.SolidUV(Pal.WoodLight));
            mb.Box(new Vector3(0f, 0.32f, -1.9f), new Vector3(1.0f, 0.5f, 2.1f), steel);
            mb.Box(new Vector3(0f, 0.62f, -1.9f), new Vector3(0.95f, 0.14f, 2.05f), wall);
            mb.Box(new Vector3(0f, 0.75f, -2.65f), new Vector3(0.6f, 0.14f, 0.38f), wall);
            mb.Box(new Vector3(0f, 0.72f, -1.45f), new Vector3(0.97f, 0.1f, 1.3f), blue);
            mb.Box(new Vector3(0f, 0.9f, -2.95f), new Vector3(1.0f, 0.9f, 0.06f), steel);
            mb.Cylinder(new Vector3(-0.85f, 0f, -2.4f), 0.02f, 0.02f, 1.95f, 6, steel, true);
            mb.Box(new Vector3(-0.85f, 1.75f, -2.4f), new Vector3(0.16f, 0.26f, 0.05f), Atlas.ExtraUV(Px.CarGlass));
            mb.Box(new Vector3(0.95f, 1.35f, -2.85f), new Vector3(0.5f, 0.38f, 0.22f), dark);
            mb.Box(new Vector3(0.95f, 1.36f, -2.73f), new Vector3(0.42f, 0.28f, 0.01f), Atlas.SolidUV(Pal.LampBulb));
            mb.Box(new Vector3(-1.75f, 1.45f, -1.2f), new Vector3(0.05f, 2.4f, 2.6f), blue);
            mb.Box(new Vector3(-1.75f, 2.7f, -1.2f), new Vector3(0.03f, 0.03f, 3.2f), steel);
            Mesh(root, "Room", mb, UnityEngine.Rendering.ShadowCastingMode.TwoSided);   // the sun stays out
            Lamp(root, "Tube light", new Vector3(0f, h - 0.2f, -0.6f), 10f, 6f, new Color(0.92f, 0.97f, 1f));
            Lamp(root, "Window light", new Vector3(hx - 0.6f, 1.8f, -0.2f), 6f, 3f, new Color(1f, 0.96f, 0.88f));
            Lamp(root, "Fill light", new Vector3(0f, 1.7f, -1.4f), 4f, 1.6f, new Color(1f, 0.97f, 0.93f));
        }

        /// <summary>A car's inside, fitted to the model (its size from VehicleLibrary, the seats from its Vehicle Setup, in
        /// the StoryVehicle's frame: x right, z ahead, y up from the ground): grey fabric seats with headrests (the front
        /// two apart, the back a bench), a dark dashboard with its top and the wheel on the driver's side (right-hand
        /// drive), the console between the front seats, the door panels below the windows, the floor, the roof lining
        /// and the parcel shelf. The model's own panels are one-sided: from inside they were not there.</summary>
        static Vector2 steelUV() => Atlas.ExtraUV(Px.Chrome);

        public static void CarInside(Transform root, StoryVehicle v)
        {
            if (!v) return;
            v.Ensure();
            var vp = v.Parts;
            Vector3 size = new Vector3(1.75f, 1.48f, 4.4f);
            var lib = VehicleLibrary.Instance;
            int idx = string.IsNullOrEmpty(v.model) ? -1 : PoliceManager.ModelIndex(v.model);
            if (lib && idx >= 0 && lib.entries[idx].size.sqrMagnitude > 0.1f) size = lib.entries[idx].size;
            // the seats in the vehicle's frame
            var seats = new System.Collections.Generic.List<(Vector3 p, bool drive)>();
            if (vp && vp.HasSetup)
                for (int i = 0; i < vp.SeatCount; i++)
                    seats.Add((v.transform.InverseTransformPoint(vp.Frame.TransformPoint(vp.SeatData(i).pos)), vp.PoseOf(i) == SeatPose.Drive));
            if (seats.Count == 0)
            {
                seats.Add((new Vector3(0.4f, 0f, 0.1f), true)); seats.Add((new Vector3(-0.4f, 0f, 0.1f), false));
                seats.Add((new Vector3(0.45f, 0f, -0.75f), false)); seats.Add((new Vector3(-0.45f, 0f, -0.75f), false));
            }
            float frontZ = float.MinValue, backZ = float.MaxValue, driverX = 0.4f;
            foreach (var st in seats) { frontZ = Mathf.Max(frontZ, st.p.z); backZ = Mathf.Min(backZ, st.p.z); if (st.drive) driverX = st.p.x; }
            // inside the shell: the library width has the mirrors in it, the roof curves down to the sides
            // the lining just under the outer roof (28 Nov 2026: at size.y - 0.22 it cut through the sitters' heads and showed
            // as a grey bar across their faces through the windows; the story baker seats them under roof - 0.14)
            float hw = size.x * 0.5f - 0.2f, roof = size.y - 0.09f, floorY = 0.07f;   // the floor low: the sitters' feet are at the ground's height
            Debug.Log($"[Nainital] car inside: {v.model} size {size}, {seats.Count} seats, front z {frontZ:F2}, back z {backZ:F2}, driver x {driverX:F2}");
            Vector2 fabric = Atlas.SolidUV(Pal.StoneGrey), dark = Atlas.SolidUV(Pal.IronBlack), panel = Atlas.SolidUV(Pal.Concrete),
                    lining = Atlas.SolidUV(Pal.ShirtWhite), floor = Atlas.SolidUV(Pal.PantsBlack), trim = Atlas.SolidUV(Pal.WoodDark);
            var mb = new MeshBuilder();
            // dark charcoal fabric (28 Nov 2026: the flat beige boxes read as stray cubes through the windows)
            Vector2 seat = Atlas.SolidUV(Pal.PantsBlack), seam = Atlas.SolidUV(Pal.IronBlack), post = steelUV();
            // a seat: the cushion with its front lip and side bolsters, the backrest with its bolsters and stitched rows,
            // headrests on their two posts, the frame under it (owner: "seat kyun nhi bnaayi" - shaped seats, beige)
            var lean = Quaternion.Euler(-12f, 0f, 0f);   // backrests lean back
            void Seat(Vector3 c, float w, int heads)
            {
                mb.Box(new Vector3(c.x, 0.42f, c.z + 0.04f), new Vector3(w, 0.11f, 0.5f), seat);
                mb.Box(new Vector3(c.x, 0.44f, c.z + 0.3f), new Vector3(w, 0.09f, 0.08f), Quaternion.Euler(-12f, 0f, 0f), seat);
                mb.Box(new Vector3(c.x, 0.3f, c.z + 0.04f), new Vector3(w * 0.86f, 0.13f, 0.46f), dark);
                var backC = new Vector3(c.x, 0.8f, c.z - 0.24f);
                mb.Box(backC, new Vector3(w, 0.62f, 0.12f), lean, seat);
                foreach (float sx in new[] { -1f, 1f })
                {
                    mb.Box(new Vector3(c.x + sx * (w * 0.5f - 0.05f), 0.49f, c.z + 0.04f), new Vector3(0.1f, 0.07f, 0.48f), seat);
                    mb.Box(backC + lean * new Vector3(sx * (w * 0.5f - 0.05f), 0f, 0.04f), new Vector3(0.1f, 0.56f, 0.12f), lean, seat);
                }
                for (int k = 0; k < 3; k++)
                    mb.Box(backC + lean * new Vector3(0f, -0.18f + k * 0.17f, 0.062f), new Vector3(w - 0.2f, 0.012f, 0.004f), lean, seam);
                mb.Box(new Vector3(c.x, 0.477f, c.z + 0.04f), new Vector3(w - 0.2f, 0.004f, 0.012f), seam);
                // the backrest's top rolled round (28 Nov 2026: the flat boxes read as cubes through the windows)
                Vector3 topL = backC + lean * new Vector3(-w * 0.5f + 0.04f, 0.31f, 0f), topR = backC + lean * new Vector3(w * 0.5f - 0.04f, 0.31f, 0f);
                mb.Limb(topL, topR, 0.065f, 0.065f, 10, seat);
                for (int h = 0; h < heads; h++)
                {
                    float hx = heads == 1 ? c.x : c.x + (h - (heads - 1) * 0.5f) * (w / heads);
                    var hc = new Vector3(hx, 1.22f, c.z - 0.33f);
                    mb.Sphere(hc, new Vector3(0.13f, 0.095f, 0.055f), 12, 8, seat);   // a rounded pillow, not a box
                    foreach (float px in new[] { -0.07f, 0.07f }) mb.Box(hc + lean * new Vector3(px, -0.14f, 0f), new Vector3(0.015f, 0.1f, 0.015f), lean, post);
                }
            }
            foreach (var st in seats)
                if (st.p.z >= frontZ - 0.35f) Seat(st.p, 0.5f, 1);
            if (backZ < frontZ - 0.35f)
            {
                Seat(new Vector3(0f, 0f, backZ), 2f * hw - 0.08f, 3);
                mb.Box(new Vector3(0f, roof - 0.42f, backZ - 0.62f), new Vector3(2f * hw - 0.08f, 0.03f, 0.42f), dark);   // the parcel shelf
            }
            // the instruments behind the wheel and the air vents
            mb.Box(new Vector3(driverX, 1.07f, frontZ + 0.6f), new Vector3(0.38f, 0.1f, 0.2f), dark);
            mb.Box(new Vector3(driverX, 1.03f, frontZ + 0.505f), new Vector3(0.3f, 0.08f, 0.005f), Atlas.SolidUV(Pal.LampBulb));
            foreach (float vx in new[] { -0.12f, 0.12f }) mb.Box(new Vector3(vx, 0.93f, frontZ + 0.52f), new Vector3(0.16f, 0.05f, 0.02f), steelUV());
            // the dashboard: its body, its top under the windscreen, a trim strip; the console between the front seats
            float dz = frontZ + 0.68f;
            mb.Box(new Vector3(0f, 0.86f, dz), new Vector3(2f * hw, 0.3f, 0.32f), dark);
            mb.Box(new Vector3(0f, 1.02f, dz + 0.02f), new Vector3(2f * hw - 0.2f, 0.05f, 0.3f), Quaternion.Euler(-8f, 0f, 0f), dark);
            mb.Box(new Vector3(0f, 0.9f, dz - 0.215f), new Vector3(2f * hw - 0.1f, 0.04f, 0.01f), trim);
            mb.Box(new Vector3(0f, 0.55f, dz - 0.02f), new Vector3(2f * hw, 0.42f, 0.24f), dark);
            mb.Box(new Vector3(0f, 0.52f, frontZ - 0.05f), new Vector3(0.22f, 0.32f, 0.75f), dark);
            mb.Box(new Vector3(0f, 0.7f, frontZ + 0.42f), new Vector3(0.24f, 0.36f, 0.3f), dark);   // the gear / music box
            // the door panels (below the windows), the floor, the roof lining
            float z0 = backZ - 0.5f, z1 = frontZ + 0.55f;
            foreach (float sx in new[] { -1f, 1f })
            {
                mb.Box(new Vector3(sx * hw, 0.63f, (z0 + z1) * 0.5f), new Vector3(0.04f, 0.6f, z1 - z0), panel);
                mb.Box(new Vector3(sx * (hw - 0.05f), 0.76f, (z0 + z1) * 0.5f), new Vector3(0.08f, 0.04f, z1 - z0 - 0.3f), dark);   // the armrest line
            }
            mb.Box(new Vector3(0f, floorY, (z0 + dz) * 0.5f), new Vector3(2f * hw, 0.03f, dz - z0), floor);
            // the lining over the heads only: up there the roof curves down to the windows and the screens, and a wider sheet
            // poked out through the roof (28 Nov 2026)
            mb.Box(new Vector3(0f, roof, (backZ + frontZ) * 0.5f), new Vector3(2f * hw - 0.62f, 0.02f, frontZ - backZ + 0.1f), lining);
            // the underbody under the cabin only, inside the body's sides, just under the sitters' feet (an upturned car
            // shows its floor: no feet through it). 28 Nov 2026: it was the car's full length and wider than the body, at the
            // road: a black mat round the wheels, a table top on the upturned car.
            // 29 Nov 2026 (owner: "car ulti hai to ek cube plane dikhra hai"): it hung at the road's height, below the body's
            // floor, so the upturned car wore a black slab; now just inside the body's own floor, and no side skirts
            var bodyMf = ClearWindscreens(v, hw, frontZ, backZ);
            // the cabin floor at the doors' bottom line (the sills), so from the side it is inside the body (29 Nov 2026:
            // at the body's lowest point it showed under the doors as a slab, "cube jameen se thoda upr"); the sitters'
            // legs are folded above it by SeatedLegs
            // (a car's floor sits about a ground clearance up, below the doors' bottom line: dark, set in from the sides so
            // from a low view it reads as the underbody, not a slab)
            float sill = SillHeight(v, bodyMf, hw, z0, z1);
            float floorAt = Mathf.Clamp(sill - 0.08f, 0.12f, 0.2f);
            v.cabinFloor = floorAt + 0.01f;
            Debug.Log($"[Nainital] car inside {v.name}: sills at {sill:F2} m, cabin floor {v.cabinFloor:F2}");
            mb.Box(new Vector3(0f, floorAt, (z0 + z1) * 0.5f), new Vector3(2f * hw - 0.3f, 0.02f, z1 - z0 - 0.1f), dark);   // under the soles
            Mesh(root, "Car inside", mb, UnityEngine.Rendering.ShadowCastingMode.On);
            // the steering wheel on its column, in front of the driver, tilted towards him
            var wheel = new MeshBuilder();
            wheel.Cylinder(new Vector3(0f, -0.015f, 0f), 0.19f, 0.19f, 0.03f, 20, dark, true, true);
            wheel.Cylinder(new Vector3(0f, -0.2f, 0f), 0.03f, 0.03f, 0.2f, 8, dark, true, false);
            var w0 = Mesh(root, "Steering wheel", wheel, UnityEngine.Rendering.ShadowCastingMode.On);
            w0.transform.localPosition = new Vector3(driverX, 0.98f, frontZ + 0.45f);
            w0.transform.localRotation = Quaternion.Euler(-62f, 0f, 0f);
        }

        /// <summary>The model's body mesh (two materials: paint, glass) and its transform, or null.</summary>
        static MeshFilter BodyOf(StoryVehicle v)
        {
            foreach (var mf in v.GetComponentsInChildren<MeshFilter>(true))
                if (mf.name == "Body" && mf.sharedMesh && mf.GetComponent<MeshRenderer>() && mf.GetComponent<MeshRenderer>().sharedMaterials.Length >= 2) return mf;
            return null;
        }

        /// <summary>The bottom of the doors (the sills) along the cabin, in the vehicle's frame: the lowest body vertex out at
        /// the sides between the wheels (most of them: a few low points are ignored).</summary>
        static float SillHeight(StoryVehicle v, MeshFilter mf, float hw, float z0, float z1)
        {
            if (!mf || !mf.sharedMesh || !mf.sharedMesh.isReadable) return 0.28f;
            var vs = mf.sharedMesh.vertices;
            var ys = new System.Collections.Generic.List<float>();
            for (int i = 0; i < vs.Length; i++)
            {
                var p = v.transform.InverseTransformPoint(mf.transform.TransformPoint(vs[i]));
                if (Mathf.Abs(p.x) > hw && p.z > z0 + 0.2f && p.z < z1 - 0.2f && p.y > 0.05f && p.y < 0.7f) ys.Add(p.y);
            }
            if (ys.Count < 10) return 0.28f;
            ys.Sort();
            return ys[ys.Count / 50];   // the 2nd percentile
        }

        const string ClearSuffix = " (clear glass)";

        /// <summary>The front and back windscreens of a story car made glass (29 Nov 2026, owner: "car ka front seesha
        /// white hai..transparent krdo"): this model paints them on the body (only the side windows are in its glass
        /// submesh), and from inside the painted body reads as a white wall. The body's triangles above the beltline that
        /// face ahead / back on the slope, away from the pillars, move to the glass submesh - in a copy for the story cars
        /// only, made in the editor and kept at Resources/StoryMeshes (vehicle models are not readable on the phone).
        /// Returns the body's MeshFilter (now on the copy) or null.</summary>
        static MeshFilter ClearWindscreens(StoryVehicle v, float hw, float frontZ, float backZ)
        {
            var mf = BodyOf(v);
            if (!mf || mf.sharedMesh.name.EndsWith(ClearSuffix)) return mf;
            var src = mf.sharedMesh;
            // (the file named by the model too: several models call their body mesh "Body.004")
            string model = mf.GetComponent<MeshRenderer>().sharedMaterials[0] ? mf.GetComponent<MeshRenderer>().sharedMaterials[0].name : "car";
            string name = src.name + ClearSuffix, file = "StoryMeshes/" + model.Replace(' ', '_') + "_" + src.name.Replace(' ', '_') + "_clearglass";
            var made = Resources.Load<Mesh>(file);
#if UNITY_EDITOR
            if (!made)
            {
                var vs = src.vertices;
                var local = new Vector3[vs.Length];
                for (int i = 0; i < vs.Length; i++) local[i] = v.transform.InverseTransformPoint(mf.transform.TransformPoint(vs[i]));
                var paint = src.GetTriangles(0);
                var glass = new System.Collections.Generic.List<int>(src.GetTriangles(1));
                var keep = new System.Collections.Generic.List<int>(paint.Length);
                int moved = 0;
                for (int k = 0; k < paint.Length; k += 3)
                {
                    Vector3 a = local[paint[k]], b = local[paint[k + 1]], c = local[paint[k + 2]];
                    var n = Vector3.Cross(b - a, c - a); float area = n.magnitude; n = area > 1e-9f ? n / area : Vector3.zero;
                    var ce = (a + b + c) / 3f;
                    // (the winding may face either way: test the normal's line, not its side)
                    bool up = ce.y > 0.98f, slope = Mathf.Abs(n.z) > 0.4f && Mathf.Abs(n.y) > 0.2f && Mathf.Abs(n.x) < 0.35f;
                    bool inner = Mathf.Abs(ce.x) < hw - 0.1f;
                    bool ends = ce.z > frontZ + 0.3f || ce.z < backZ - 0.3f;
                    var to = up && slope && inner && ends ? glass : keep;
                    to.Add(paint[k]); to.Add(paint[k + 1]); to.Add(paint[k + 2]);
                    if (to == glass) moved++;
                }
                if (moved == 0) return mf;
                var m = Object.Instantiate(src);
                m.name = name;
                m.SetTriangles(keep, 0);
                m.SetTriangles(glass, 1);
                m.UploadMeshData(false);
                System.IO.Directory.CreateDirectory("Assets/Resources/StoryMeshes");
                UnityEditor.AssetDatabase.CreateAsset(m, "Assets/Resources/" + file + ".asset");
                made = m;
                Debug.Log($"[Nainital] story car {v.name}: {moved} windscreen triangles made glass -> Resources/{file}.asset");
            }
#endif
            if (made) mf.sharedMesh = made;
            return mf;
        }

        /// <summary>The 108's back seen from inside (the model has no inside): white walls, a red stripe, the stretcher,
        /// a cabinet, the back door's window open to the road behind; a cold light.</summary>
        public static void AmbulanceInside(Transform root)
        {
            var mb = new MeshBuilder();
            Vector2 wall = Atlas.SolidUV(Pal.ShirtWhite), floor = Atlas.SolidUV(Pal.StoneGrey), steel = Atlas.ExtraUV(Px.Chrome), red = Atlas.SolidUV(Pal.TempleRed);
            float w = 0.85f, y0 = 0.62f, y1 = 2.25f, z0 = -2.45f, z1 = 0.55f;
            mb.Quad(new Vector3(-w, y0, z0), new Vector3(w, y0, z0), new Vector3(w, y0, z1), new Vector3(-w, y0, z1), floor, Vector3.up);
            mb.Quad(new Vector3(-w, y1, z1), new Vector3(w, y1, z1), new Vector3(w, y1, z0), new Vector3(-w, y1, z0), wall, Vector3.down);
            mb.Quad(new Vector3(-w, y0, z1), new Vector3(-w, y0, z0), new Vector3(-w, y1, z0), new Vector3(-w, y1, z1), wall, Vector3.right);
            mb.Quad(new Vector3(w, y0, z0), new Vector3(w, y0, z1), new Vector3(w, y1, z1), new Vector3(w, y1, z0), wall, Vector3.left);
            mb.Quad(new Vector3(w, y0, z1), new Vector3(-w, y0, z1), new Vector3(-w, y1, z1), new Vector3(w, y1, z1), wall, Vector3.back);
            float wx = 0.45f, wy0 = 1.15f, wy1 = 1.75f;
            mb.Quad(new Vector3(-w, y0, z0), new Vector3(-w, y1, z0), new Vector3(-wx, y1, z0), new Vector3(-wx, y0, z0), wall, Vector3.forward);
            mb.Quad(new Vector3(wx, y0, z0), new Vector3(wx, y1, z0), new Vector3(w, y1, z0), new Vector3(w, y0, z0), wall, Vector3.forward);
            mb.Quad(new Vector3(-wx, y0, z0), new Vector3(-wx, wy0, z0), new Vector3(wx, wy0, z0), new Vector3(wx, y0, z0), wall, Vector3.forward);
            mb.Quad(new Vector3(-wx, wy1, z0), new Vector3(-wx, y1, z0), new Vector3(wx, y1, z0), new Vector3(wx, wy1, z0), wall, Vector3.forward);
            mb.Box(new Vector3(-w + 0.01f, 1.35f, (z0 + z1) * 0.5f), new Vector3(0.01f, 0.08f, z1 - z0), red);
            mb.Box(new Vector3(0.15f, 0.95f, -0.9f), new Vector3(0.62f, 0.08f, 1.9f), wall);
            mb.Box(new Vector3(0.15f, 0.78f, -0.9f), new Vector3(0.55f, 0.3f, 1.7f), steel);
            mb.Box(new Vector3(-w + 0.22f, 1.5f, -1.2f), new Vector3(0.4f, 0.9f, 1.2f), wall);
            // a real 108 inside (29 Nov 2026, owner: "andr aise lgega ki real ambualnce hai...like + sign something"): red
            // crosses on the back doors, the blue star of life, oxygen cylinders, the monitor with its trace, glass-fronted
            // cabinets, a drip bag, grab rails, the door's bar and a red-white stripe round the walls
            Vector2 crossRed = Atlas.ExtraUV(Px.FlagRed), starBlue = Atlas.ExtraUV(Px.FlagBlue), white = Atlas.ExtraUV(Px.FlagWhite),
                    green = Atlas.SolidUV(Pal.BoatGreen), dark = Atlas.SolidUV(Pal.IronBlack), trace = Atlas.SolidUV(Pal.JacketGreen),
                    glass = Atlas.ExtraUV(Px.CarGlass);
            float zb = z0 + 0.012f;   // just inside the back doors
            foreach (float sx in new[] { -0.66f, 0.66f })
            {
                mb.Box(new Vector3(sx, 1.42f, zb), new Vector3(0.26f, 0.08f, 0.01f), crossRed);   // the cross on each door
                mb.Box(new Vector3(sx, 1.42f, zb), new Vector3(0.08f, 0.26f, 0.01f), crossRed);
            }
            mb.Box(new Vector3(0f, 1.0f, zb + 0.03f), new Vector3(0.8f, 0.03f, 0.03f), steel);   // the door's bar
            // the star of life on the right wall: three blue bars at 60 degrees, the white staff over them
            Vector3 starAt = new Vector3(w - 0.012f, 1.75f, -2.0f);
            for (int k = 0; k < 3; k++) mb.Box(starAt, new Vector3(0.01f, 0.3f, 0.09f), Quaternion.Euler(k * 60f, 0f, 0f), starBlue);
            mb.Box(starAt + new Vector3(-0.004f, 0f, 0f), new Vector3(0.01f, 0.22f, 0.018f), white);
            // the stripe: red over white, along both walls
            foreach (float sx in new[] { -1f, 1f })
            {
                mb.Box(new Vector3(sx * (w - 0.01f), 1.12f, (z0 + z1) * 0.5f), new Vector3(0.012f, 0.06f, z1 - z0), crossRed);
                mb.Box(new Vector3(sx * (w - 0.01f), 1.06f, (z0 + z1) * 0.5f), new Vector3(0.012f, 0.05f, z1 - z0), white);
            }
            // oxygen: two green cylinders strapped by the back door (left), their grey valves
            foreach (float cz in new[] { -2.2f, -1.98f })
            {
                mb.Cylinder(new Vector3(-w + 0.13f, y0, cz), 0.09f, 0.09f, 0.95f, 12, green, true);
                mb.Cylinder(new Vector3(-w + 0.13f, y0 + 0.95f, cz), 0.03f, 0.03f, 0.1f, 6, steel, true);
            }
            mb.Box(new Vector3(-w + 0.13f, y0 + 0.7f, -2.09f), new Vector3(0.2f, 0.04f, 0.5f), dark);   // their strap
            // the monitor on the right wall, a green trace across its screen
            mb.Box(new Vector3(w - 0.08f, 1.55f, -1.4f), new Vector3(0.14f, 0.3f, 0.4f), dark);
            mb.Box(new Vector3(w - 0.152f, 1.56f, -1.4f), new Vector3(0.005f, 0.2f, 0.32f), Atlas.SolidUV(Pal.IronBlack));
            for (int k = 0; k < 6; k++)
                mb.Box(new Vector3(w - 0.156f, 1.56f + (k % 2 == 0 ? 0f : 0.04f), -1.55f + k * 0.055f), new Vector3(0.004f, 0.012f, 0.06f), Quaternion.Euler(k % 2 == 0 ? 35f : -35f, 0f, 0f), trace);
            // glass-fronted cabinets high on the right wall, steel handles
            for (int k = 0; k < 3; k++)
            {
                float cz = -0.9f + k * 0.42f;
                mb.Box(new Vector3(w - 0.17f, 1.92f, cz), new Vector3(0.34f, 0.4f, 0.4f), wall);
                mb.Box(new Vector3(w - 0.345f, 1.92f, cz), new Vector3(0.01f, 0.32f, 0.34f), glass);
                mb.Box(new Vector3(w - 0.355f, 1.8f, cz + 0.12f), new Vector3(0.02f, 0.06f, 0.02f), steel);
            }
            // the drip: a bag on the pole's hook
            mb.Box(new Vector3(-0.85f, 1.78f, -2.4f), new Vector3(0.1f, 0.16f, 0.04f), white);
            mb.Cylinder(new Vector3(-0.85f, 1.5f, -2.4f), 0.004f, 0.004f, 0.2f, 4, white, false);
            // grab rails along the ceiling
            foreach (float sx in new[] { -0.35f, 0.35f })
                mb.Box(new Vector3(sx, y1 - 0.12f, (z0 + z1) * 0.5f), new Vector3(0.03f, 0.03f, z1 - z0 - 0.4f), steel);
            // no sun shadows inside: the moving body's shadow (and the cascades shifting with it) crawled over the walls
            // as it drove (owner, 29 Nov 2026: "ambulance ke andr wierd shadows aari hain..chlte pe"); the inside is lit by
            // its own lamp, a touch brighter for it
            var inside = Mesh(root, "Inside", mb, UnityEngine.Rendering.ShadowCastingMode.Off);
            inside.GetComponent<MeshRenderer>().receiveShadows = false;
            Lamp(root, "Inside light", new Vector3(0f, y1 - 0.15f, -0.8f), 3.8f, 2.0f, new Color(0.85f, 0.95f, 1f));
        }
    }
}
