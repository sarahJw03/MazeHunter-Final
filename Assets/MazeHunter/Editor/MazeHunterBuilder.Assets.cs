using System;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.Audio;
using Object = UnityEngine.Object;

namespace MazeHunter.EditorTools
{
    /// <summary>
    /// Part 2 of the builder: generates the art and audio assets.
    /// All sounds are synthesised and all icons are drawn here, so the
    /// project contains no third-party assets.
    /// </summary>
    public static partial class MazeHunterBuilder
    {
        // Generated assets, shared by the prefab and scene steps.
        static SoundLibrary soundLibrary;
        static AudioMixer mixer;
        static AudioMixerGroup musicGroup, sfxGroup;

        static Sprite iconSpeed, iconLife, iconFreeze, iconEliminate, iconCoin, iconKey, iconLock, iconHeart, circleSprite, panelSprite;
        static Texture2D floorTexture, particleTexture;

        static Material matWall, matPlayer, matVisor, matEnemy, matEnemyEye, matKey, matCoin, matDoor, matDoorFrame, matExitPad, matParticle;
        static Material[] matFloor;

        static RuntimeAnimatorController animPlayer, animEnemy, animDoor, animCoin, animKey;
        static AbilityDefinition[] abilityDefinitions;

        // ================================================================== AUDIO

        const int SampleRate = 44100;
        static System.Random noiseRandom = new System.Random(7);

        static float Noise() => (float)(noiseRandom.NextDouble() * 2.0 - 1.0);
        static float Sine(float freq, float t) => Mathf.Sin(2f * Mathf.PI * freq * t);
        static float Square(float freq, float t) => Sine(freq, t) >= 0f ? 1f : -1f;
        static float Triangle(float freq, float t) => 2f * Mathf.Abs(2f * (t * freq - Mathf.Floor(t * freq + 0.5f))) - 1f;
        static float Decay(float t, float length) => Mathf.Clamp01(1f - t / length) * Mathf.Clamp01(t / 0.005f);
        static float Midi(int note) => 440f * Mathf.Pow(2f, (note - 69) / 12f);

        /// <summary>Plays a list of notes one after another (used for jingles).</summary>
        static float Notes(float t, float noteLength, float[] freqs, float lastHold = 0f)
        {
            int i = Mathf.Min((int)(t / noteLength), freqs.Length - 1);
            float local = t - i * noteLength;
            float len = i == freqs.Length - 1 ? noteLength + lastHold : noteLength;
            float env = Decay(local, len);
            return (Sine(freqs[i], t) * 0.7f + Triangle(freqs[i] * 2f, t) * 0.15f) * env;
        }

        static AudioClip MakeClip(string name, float seconds, Func<float, float> sample, float gain = 0.8f)
        {
            int count = (int)(seconds * SampleRate);
            byte[] wav = new byte[44 + count * 2];
            WriteWavHeader(wav, count);
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)SampleRate;
                float v = Mathf.Clamp(sample(t) * gain, -1f, 1f);
                short s = (short)(v * 32000f);
                wav[44 + i * 2] = (byte)(s & 0xff);
                wav[45 + i * 2] = (byte)((s >> 8) & 0xff);
            }
            string path = $"{AudioDir}/{name}.wav";
            File.WriteAllBytes(path, wav);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            return AssetDatabase.LoadAssetAtPath<AudioClip>(path);
        }

        static void WriteWavHeader(byte[] b, int samples)
        {
            void Str(int o, string s) { for (int i = 0; i < 4; i++) b[o + i] = (byte)s[i]; }
            void Int(int o, int v) { b[o] = (byte)v; b[o + 1] = (byte)(v >> 8); b[o + 2] = (byte)(v >> 16); b[o + 3] = (byte)(v >> 24); }
            void Short(int o, int v) { b[o] = (byte)v; b[o + 1] = (byte)(v >> 8); }
            Str(0, "RIFF"); Int(4, 36 + samples * 2); Str(8, "WAVE");
            Str(12, "fmt "); Int(16, 16); Short(20, 1); Short(22, 1);
            Int(24, SampleRate); Int(28, SampleRate * 2); Short(32, 2); Short(34, 16);
            Str(36, "data"); Int(40, samples * 2);
        }

        static void BuildAudio()
        {
            AudioClip coin = MakeClip("Coin", 0.28f, t => Sine(t < 0.07f ? 988f : 1319f, t) * Decay(t, 0.28f));
            AudioClip key = MakeClip("Key", 0.45f, t => Notes(t, 0.1f, new[] { 784f, 988f, 1319f, 1568f }, 0.05f));
            AudioClip door = MakeClip("DoorOpen", 1.0f, t =>
                (Triangle(Mathf.Lerp(110f, 55f, t), t) * 0.6f + Noise() * 0.25f) * Decay(t, 1.0f));
            AudioClip hit = MakeClip("PlayerHit", 0.4f, t =>
                (Noise() * 0.5f + Square(Mathf.Lerp(320f, 70f, t / 0.4f), t) * 0.4f) * Decay(t, 0.4f));
            AudioClip unlock = MakeClip("AbilityUnlock", 0.5f, t => Notes(t, 0.1f, new[] { 523f, 659f, 784f, 1047f }, 0.1f));
            AudioClip speed = MakeClip("SpeedBoost", 0.45f, t =>
                (Sine(Mathf.Lerp(200f, 1300f, t / 0.45f), t) * 0.5f + Noise() * 0.2f) * Decay(t, 0.45f));
            AudioClip life = MakeClip("ExtraLife", 0.55f, t =>
                Notes(t, 0.12f, new[] { 659f, 880f, 1319f }, 0.2f) * (0.8f + 0.2f * Sine(12f, t)));
            AudioClip freeze = MakeClip("Freeze", 0.8f, t =>
                (Sine(2093f, t) + Sine(2637f, t) * 0.7f + Sine(3136f, t) * 0.5f) * 0.35f * (0.6f + 0.4f * Sine(18f, t)) * Decay(t, 0.8f));
            AudioClip eliminate = MakeClip("Eliminate", 0.45f, t =>
                Square(Mathf.Lerp(1400f, 90f, t / 0.45f), t) * 0.45f * Decay(t, 0.45f));
            AudioClip denied = MakeClip("Denied", 0.22f, t => Square(170f, t) * 0.35f * (t < 0.09f || t > 0.12f ? 1f : 0f) * Decay(t, 0.22f));
            AudioClip click = MakeClip("UiClick", 0.06f, t => Sine(1250f, t) * Decay(t, 0.06f));
            AudioClip hover = MakeClip("UiHover", 0.04f, t => Sine(820f, t) * 0.5f * Decay(t, 0.04f));
            AudioClip complete = MakeClip("LevelComplete", 1.1f, t => Notes(t, 0.14f, new[] { 523f, 659f, 784f, 1047f, 1319f }, 0.4f));
            AudioClip gameOver = MakeClip("GameOver", 1.3f, t => Notes(t, 0.28f, new[] { 392f, 349f, 311f, 262f }, 0.2f));
            AudioClip victory = MakeClip("Victory", 1.8f, t => Notes(t, 0.16f, new[] { 523f, 659f, 784f, 1047f, 784f, 1047f, 1319f, 1568f }, 0.5f));
            AudioClip music = MakeMusic();

            soundLibrary = ScriptableObject.CreateInstance<SoundLibrary>();
            soundLibrary.music = music;
            soundLibrary.sounds = new[]
            {
                Entry(SoundId.Coin, coin, 0.6f), Entry(SoundId.Key, key, 0.8f), Entry(SoundId.DoorOpen, door, 0.9f),
                Entry(SoundId.PlayerHit, hit, 0.9f), Entry(SoundId.AbilityUnlock, unlock, 0.8f), Entry(SoundId.SpeedBoost, speed, 0.7f),
                Entry(SoundId.ExtraLife, life, 0.8f), Entry(SoundId.Freeze, freeze, 0.7f), Entry(SoundId.Eliminate, eliminate, 0.7f),
                Entry(SoundId.Denied, denied, 0.6f), Entry(SoundId.UiClick, click, 0.6f), Entry(SoundId.UiHover, hover, 0.35f),
                Entry(SoundId.LevelComplete, complete, 0.9f), Entry(SoundId.GameOver, gameOver, 0.9f), Entry(SoundId.Victory, victory, 0.9f),
            };
            WriteAsset(soundLibrary, $"{DataDir}/SoundLibrary.asset");

            mixer = CreateMixer($"{AudioDir}/MazeHunterMixer.mixer", out musicGroup, out sfxGroup);
        }

        static SoundLibrary.Entry Entry(SoundId id, AudioClip clip, float volume)
        {
            return new SoundLibrary.Entry { id = id, clip = clip, volume = volume };
        }

        /// <summary>16-second loop: A minor - F - C - G, bass on every beat and an arpeggio on top.</summary>
        static AudioClip MakeMusic()
        {
            int[][] chords = { new[] { 57, 60, 64 }, new[] { 53, 57, 60 }, new[] { 48, 52, 55 }, new[] { 55, 59, 62 } };
            const float beat = 0.5f;               // 120 BPM
            const float barLength = beat * 4f;
            return MakeClip("Music", 16f, t =>
            {
                int bar = (int)(t / barLength);
                int[] chord = chords[(bar / 2) % 4];
                float inBeat = t % beat;
                float bass = Triangle(Midi(chord[0] - 12), t) * 0.35f * Decay(inBeat, beat);
                float eighth = beat / 2f;
                int step = (int)(t / eighth);
                int note = chord[step % 3] + 12;
                float arp = Sine(Midi(note), t) * 0.18f * Decay(t % eighth, eighth);
                float pad = (Sine(Midi(chord[1]), t) + Sine(Midi(chord[2]), t)) * 0.05f;
                return bass + arp + pad;
            }, 0.7f);
        }

        /// <summary>
        /// Creates an Audio Mixer with Music and SFX groups and exposes their volumes
        /// as "MusicVolume" and "SfxVolume". Unity has no public API to create mixers,
        /// so this uses the editor's internal mixer class through reflection.
        /// </summary>
        static AudioMixer CreateMixer(string path, out AudioMixerGroup music, out AudioMixerGroup sfx)
        {
            music = null;
            sfx = null;
            // A mixer made by an earlier run is kept, so its GUID and settings never change.
            AudioMixer existing = AssetDatabase.LoadAssetAtPath<AudioMixer>(path);
            if (existing != null && existing.GetFloat("MusicVolume", out _) && existing.GetFloat("SfxVolume", out _))
            {
                music = existing.FindMatchingGroups("Music")[0];
                sfx = existing.FindMatchingGroups("SFX")[0];
                return existing;
            }

            try
            {
                if (existing != null) AssetDatabase.DeleteAsset(path);

                const BindingFlags all = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;
                Assembly editorAssembly = typeof(Editor).Assembly;
                Type controllerType = editorAssembly.GetType("UnityEditor.Audio.AudioMixerController");
                object controller = controllerType.GetMethod("CreateMixerControllerAtPath", all).Invoke(null, new object[] { path });
                object master = controllerType.GetProperty("masterGroup", all).GetValue(controller);
                MethodInfo createGroup = controllerType.GetMethod("CreateNewGroup", all);
                MethodInfo addChild = controllerType.GetMethod("AddChildToParent", all);
                MethodInfo addToView = controllerType.GetMethod("AddGroupToCurrentView", all);

                object musicGroupController = createGroup.Invoke(controller, new object[] { "Music", false });
                AddChildGroup(controller, addChild, master, musicGroupController);
                object sfxGroupController = createGroup.Invoke(controller, new object[] { "SFX", false });
                AddChildGroup(controller, addChild, master, sfxGroupController);
                if (addToView != null)
                {
                    addToView.Invoke(controller, new[] { musicGroupController });
                    addToView.Invoke(controller, new[] { sfxGroupController });
                }

                // Save first: exposing parameters on a mixer that was never saved fails in Unity 6.
                EditorUtility.SetDirty((Object)controller);
                AssetDatabase.SaveAssets();
                ExposeVolume(controllerType, controller, musicGroupController, "MusicVolume", editorAssembly);
                ExposeVolume(controllerType, controller, sfxGroupController, "SfxVolume", editorAssembly);

                EditorUtility.SetDirty((Object)controller);
                AssetDatabase.SaveAssets();

                AudioMixer result = AssetDatabase.LoadAssetAtPath<AudioMixer>(path);
                music = result.FindMatchingGroups("Music")[0];
                sfx = result.FindMatchingGroups("SFX")[0];
                return result;
            }
            catch (Exception e)
            {
                Exception inner = e.InnerException ?? e;
                Debug.LogWarning("Could not create the Audio Mixer automatically, AudioManager will use its fallback. " + inner.Message);
                return null;
            }
        }

        /// <summary>Puts a new group under the Master group (older Unity versions have a helper method for it).</summary>
        static void AddChildGroup(object controller, MethodInfo addChild, object parent, object child)
        {
            if (addChild != null)
            {
                addChild.Invoke(controller, new[] { child, parent });
                return;
            }
            const BindingFlags all = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;
            PropertyInfo children = parent.GetType().GetProperty("children", all);
            Array current = (Array)children.GetValue(parent);
            Array updated = Array.CreateInstance(current.GetType().GetElementType(), current.Length + 1);
            Array.Copy(current, updated, current.Length);
            updated.SetValue(child, current.Length);
            children.SetValue(parent, updated);
        }

        static void ExposeVolume(Type controllerType, object controller, object group, string name, Assembly editorAssembly)
        {
            const BindingFlags all = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;
            object guid = group.GetType().GetMethod("GetGUIDForVolume", all).Invoke(group, null);
            Type pathType = editorAssembly.GetType("UnityEditor.Audio.AudioGroupParameterPath");
            object parameterPath = Activator.CreateInstance(pathType, all, null, new[] { group, guid }, null);
            controllerType.GetMethod("AddExposedParameter", all).Invoke(controller, new[] { parameterPath });

            PropertyInfo exposedProperty = controllerType.GetProperty("exposedParameters", all);
            Array exposed = (Array)exposedProperty.GetValue(controller);
            Type elementType = exposed.GetType().GetElementType();
            FieldInfo guidField = elementType.GetField("guid", all);
            FieldInfo nameField = elementType.GetField("name", all);
            for (int i = 0; i < exposed.Length; i++)
            {
                object element = exposed.GetValue(i);
                if (!guidField.GetValue(element).Equals(guid)) continue;
                nameField.SetValue(element, name);
                exposed.SetValue(element, i);
            }
            exposedProperty.SetValue(controller, exposed);
        }

        // ================================================================== TEXTURES AND ICONS

        static void BuildTexturesAndIcons()
        {
            Color white = Color.white;
            iconSpeed = MakeIcon("Icon_SpeedBoost", new Color(0.15f, 0.55f, 0.95f), white, (u, v) =>
            {
                for (int k = 0; k < 2; k++)
                {
                    float d = (u - (-0.3f + k * 0.45f)) + Mathf.Abs(v) * 0.85f - 0.2f;
                    if (Mathf.Abs(d) < 0.13f && Mathf.Abs(v) < 0.5f) return true;
                }
                return false;
            });
            iconLife = MakeIcon("Icon_ExtraLife", new Color(0.85f, 0.2f, 0.35f), white, (u, v) => Heart(u * 1.25f, v * 1.25f + 0.15f) || (Mathf.Abs(u - 0.55f) < 0.06f && Mathf.Abs(v + 0.45f) < 0.2f) || (Mathf.Abs(u - 0.55f) < 0.2f && Mathf.Abs(v + 0.45f) < 0.06f));
            iconFreeze = MakeIcon("Icon_FreezeEnemies", new Color(0.25f, 0.75f, 0.9f), white, (u, v) =>
            {
                float r = Mathf.Sqrt(u * u + v * v);
                if (r < 0.14f) return true;
                if (r > 0.68f) return false;
                for (int k = 0; k < 3; k++)
                {
                    float a = k * Mathf.PI / 3f;
                    if (Mathf.Abs(-Mathf.Sin(a) * u + Mathf.Cos(a) * v) < 0.065f) return true;
                }
                return false;
            });
            iconEliminate = MakeIcon("Icon_EliminateEnemy", new Color(0.75f, 0.25f, 0.9f), white, (u, v) =>
            {
                float r = Mathf.Sqrt(u * u + v * v);
                if (r > 0.42f && r < 0.54f) return true;
                if (r < 0.08f) return true;
                if (Mathf.Abs(u) < 0.05f && Mathf.Abs(v) > 0.22f && Mathf.Abs(v) < 0.75f) return true;
                if (Mathf.Abs(v) < 0.05f && Mathf.Abs(u) > 0.22f && Mathf.Abs(u) < 0.75f) return true;
                return false;
            });
            iconCoin = MakeIcon("Icon_Coin", new Color(0.95f, 0.75f, 0.15f), new Color(1f, 0.95f, 0.6f), (u, v) =>
            {
                float r = Mathf.Sqrt(u * u + v * v);
                return r < 0.55f && !(r > 0.4f && r < 0.47f);
            }, false);
            iconKey = MakeIcon("Icon_Key", new Color(0.95f, 0.7f, 0.1f), new Color(1f, 0.9f, 0.4f), (u, v) =>
            {
                float hx = u + 0.42f;
                float hr = Mathf.Sqrt(hx * hx + v * v);
                if (hr > 0.13f && hr < 0.3f) return true;
                if (u > -0.14f && u < 0.7f && Mathf.Abs(v) < 0.07f) return true;
                if ((Mathf.Abs(u - 0.42f) < 0.06f || Mathf.Abs(u - 0.62f) < 0.06f) && v < 0f && v > -0.28f) return true;
                return false;
            }, false);
            iconLock = MakeIcon("Icon_Lock", new Color(0.2f, 0.2f, 0.25f), new Color(0.9f, 0.9f, 0.95f), (u, v) =>
            {
                if (Mathf.Abs(u) < 0.38f && v > -0.5f && v < 0.08f) return true;
                float r = Mathf.Sqrt(u * u + (v - 0.08f) * (v - 0.08f));
                return v > 0.08f && r > 0.18f && r < 0.3f;
            }, false);
            iconHeart = MakeIcon("Icon_Heart", new Color(0.9f, 0.2f, 0.3f), new Color(1f, 0.4f, 0.45f), (u, v) => Heart(u * 1.15f, v * 1.15f + 0.1f), false);
            circleSprite = MakeIcon("Circle", Color.white, Color.white, (u, v) => false);
            panelSprite = MakePanelSprite();

            floorTexture = MakeTexture("FloorTile", 256, (x, y) =>
            {
                bool line = x % 128 < 4 || y % 128 < 4;
                bool checker = ((x / 128) + (y / 128)) % 2 == 0;
                float shade = checker ? 0.9f : 0.82f;
                return line ? new Color(0.55f, 0.6f, 0.7f) : new Color(shade, shade, shade);
            }, TextureWrapMode.Repeat);

            particleTexture = MakeTexture("ParticleSoft", 64, (x, y) =>
            {
                float dx = (x - 31.5f) / 31.5f, dy = (y - 31.5f) / 31.5f;
                float a = Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy));
                return new Color(1f, 1f, 1f, a * a);
            }, TextureWrapMode.Clamp);
        }

        static bool Heart(float x, float y)
        {
            float a = x * x + y * y - 1f;
            return a * a * a - x * x * y * y * y <= 0f;
        }

        /// <summary>Draws a 128x128 round icon: coloured disc + white shape, 4x4 anti-aliasing.</summary>
        static Sprite MakeIcon(string name, Color background, Color foreground, Func<float, float, bool> shape, bool drawDisc = true)
        {
            const int size = 128;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color[] pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float bg = 0f, fg = 0f;
                    for (int sy = 0; sy < 4; sy++)
                    {
                        for (int sx = 0; sx < 4; sx++)
                        {
                            float u = ((x + (sx + 0.5f) / 4f) / size) * 2f - 1f;
                            float v = ((y + (sy + 0.5f) / 4f) / size) * 2f - 1f;
                            float r = Mathf.Sqrt(u * u + v * v);
                            if (shape(u, v)) fg += 1f / 16f;
                            else if (drawDisc && r < 0.94f) bg += 1f / 16f;
                        }
                    }
                    Color c = foreground * fg + background * bg;
                    c.a = Mathf.Clamp01(fg + bg);
                    if (c.a > 0f) { c.r /= c.a; c.g /= c.a; c.b /= c.a; }
                    pixels[y * size + x] = c;
                }
            }
            tex.SetPixels(pixels);
            tex.Apply();
            return SaveSprite(tex, name);
        }

        static Sprite MakePanelSprite()
        {
            // 64x64 white rounded rectangle, used 9-sliced for buttons and panels.
            const int size = 64;
            const float radius = 14f;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float cx = Mathf.Clamp(x + 0.5f, radius, size - radius);
                    float cy = Mathf.Clamp(y + 0.5f, radius, size - radius);
                    float d = Mathf.Sqrt((x + 0.5f - cx) * (x + 0.5f - cx) + (y + 0.5f - cy) * (y + 0.5f - cy));
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(radius - d)));
                }
            }
            tex.Apply();
            Sprite s = SaveSprite(tex, "RoundedPanel", new Vector4(radius + 2, radius + 2, radius + 2, radius + 2));
            return s;
        }

        static Sprite SaveSprite(Texture2D tex, string name, Vector4 border = default)
        {
            string path = $"{IconsDir}/{name}.png";
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            TextureImporter importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.spriteBorder = border;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        static Texture2D MakeTexture(string name, int size, Func<int, int, Color> pixel, TextureWrapMode wrap)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                    tex.SetPixel(x, y, pixel(x, y));
            tex.Apply();
            string path = $"{TexturesDir}/{name}.png";
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            TextureImporter importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.wrapMode = wrap;
            importer.alphaIsTransparency = true;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        // ================================================================== MATERIALS

        static void BuildMaterials()
        {
            matFloor = new Material[3];
            Color[] floorTints = { new Color(0.75f, 0.85f, 0.95f), new Color(0.85f, 0.8f, 0.95f), new Color(0.95f, 0.8f, 0.75f) };
            for (int i = 0; i < 3; i++)
            {
                matFloor[i] = Lit($"Floor_Level{i + 1}", floorTints[i], 0.2f);
                matFloor[i].SetTexture("_BaseMap", floorTexture);
            }
            matWall = Lit("Wall", new Color(0.22f, 0.27f, 0.38f), 0.35f);
            matPlayer = Lit("Player", new Color(0.2f, 0.65f, 1f), 0.6f);
            matVisor = Lit("PlayerVisor", new Color(0.1f, 0.1f, 0.12f), 0.9f, new Color(0.2f, 1f, 1f) * 2f);
            matEnemy = Lit("Enemy", new Color(0.85f, 0.25f, 0.2f), 0.5f);
            matEnemyEye = Lit("EnemyEye", Color.white, 0.8f, new Color(1f, 0.95f, 0.6f) * 1.5f);
            matKey = Lit("Key", new Color(1f, 0.78f, 0.15f), 0.85f, new Color(1f, 0.6f, 0.05f) * 1.2f);
            matKey.SetFloat("_Metallic", 0.8f);
            matCoin = Lit("Coin", new Color(1f, 0.85f, 0.25f), 0.9f, new Color(0.9f, 0.6f, 0.05f) * 0.6f);
            matCoin.SetFloat("_Metallic", 0.9f);
            matDoor = Lit("Door", new Color(0.35f, 0.25f, 0.2f), 0.4f);
            matDoorFrame = Lit("DoorFrame", new Color(0.15f, 0.15f, 0.18f), 0.6f);
            matExitPad = Lit("ExitPad", new Color(0.2f, 0.8f, 0.35f), 0.5f, new Color(0.1f, 0.9f, 0.3f) * 1.5f);

            matParticle = new Material(Shader.Find("Sprites/Default")) { name = "Particle" };
            matParticle.mainTexture = particleTexture;
            WriteAsset(matParticle, $"{MaterialsDir}/Particle.mat");
        }

        static Material Lit(string name, Color color, float smoothness, Color? emission = null)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            Material m = new Material(shader) { name = name };
            m.SetColor("_BaseColor", color);
            m.SetFloat("_Smoothness", smoothness);
            if (emission.HasValue)
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", emission.Value);
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            }
            WriteAsset(m, $"{MaterialsDir}/{name}.mat");
            return m;
        }

        // ================================================================== ANIMATIONS
        // Every moving object uses an Animator Controller with a state machine.

        static void BuildAnimations()
        {
            // Player: Idle <-> Run, driven by the "Speed" float parameter.
            AnimationClip idle = Clip("Player_Idle", true,
                Curve("Body", "m_LocalPosition.y", Wave(1.4f, 0f, 0.05f)),
                Curve("Body", "m_LocalScale.y", Wave(1.4f, 1f, 1.03f)));
            AnimationClip run = Clip("Player_Run", true,
                Curve("Body", "m_LocalPosition.y", Wave(0.32f, 0f, 0.16f)),
                Curve("Body", "localEulerAnglesRaw.x", Constant(0.32f, 10f)));
            AnimatorController player = NewController("Player");
            player.AddParameter("Speed", AnimatorControllerParameterType.Float);
            AnimatorStateMachine psm = player.layers[0].stateMachine;
            AnimatorState sIdle = psm.AddState("Idle"); sIdle.motion = idle;
            AnimatorState sRun = psm.AddState("Run"); sRun.motion = run;
            psm.defaultState = sIdle;
            Transition(sIdle, sRun, AnimatorConditionMode.Greater, 0.1f, "Speed");
            Transition(sRun, sIdle, AnimatorConditionMode.Less, 0.1f, "Speed");
            animPlayer = player;

            // Enemy: Patrol, Chase (Chasing bool) and Frozen (Frozen bool, from Any State).
            AnimationClip patrol = Clip("Enemy_Patrol", true,
                Curve("Body", "m_LocalPosition.y", Wave(0.9f, 0f, 0.12f)));
            AnimationClip chase = Clip("Enemy_Chase", true,
                Curve("Body", "m_LocalPosition.y", Wave(0.35f, 0f, 0.2f)),
                Curve("Body", "m_LocalScale.x", Wave(0.35f, 1f, 1.12f)),
                Curve("Body", "m_LocalScale.z", Wave(0.35f, 1f, 1.12f)));
            AnimationClip frozen = Clip("Enemy_Frozen", false,
                Curve("Body", "m_LocalPosition.y", Constant(0.5f, 0f)),
                Curve("Body", "m_LocalScale.y", Constant(0.5f, 0.85f)));
            AnimatorController enemy = NewController("Enemy");
            enemy.AddParameter("Chasing", AnimatorControllerParameterType.Bool);
            enemy.AddParameter("Frozen", AnimatorControllerParameterType.Bool);
            AnimatorStateMachine esm = enemy.layers[0].stateMachine;
            AnimatorState sPatrol = esm.AddState("Patrol"); sPatrol.motion = patrol;
            AnimatorState sChase = esm.AddState("Chase"); sChase.motion = chase;
            AnimatorState sFrozen = esm.AddState("Frozen"); sFrozen.motion = frozen;
            esm.defaultState = sPatrol;
            Transition(sPatrol, sChase, AnimatorConditionMode.If, 0f, "Chasing");
            Transition(sChase, sPatrol, AnimatorConditionMode.IfNot, 0f, "Chasing");
            AnimatorStateTransition toFrozen = esm.AddAnyStateTransition(sFrozen);
            toFrozen.AddCondition(AnimatorConditionMode.If, 0f, "Frozen");
            toFrozen.hasExitTime = false;
            toFrozen.duration = 0.05f;
            toFrozen.canTransitionToSelf = false;
            Transition(sFrozen, sPatrol, AnimatorConditionMode.IfNot, 0f, "Frozen");
            animEnemy = enemy;

            // Door: Closed -> Open on the "Open" trigger. The panel sinks into the floor.
            AnimationClip closed = Clip("Door_Closed", false,
                Curve("Panel", "m_LocalPosition.y", Constant(0.5f, WallHeight / 2f)));
            AnimationCurve sink = AnimationCurve.EaseInOut(0f, WallHeight / 2f, 1.2f, -WallHeight / 2f - 0.05f);
            AnimationClip open = Clip("Door_Open", false, Curve("Panel", "m_LocalPosition.y", sink));
            AnimatorController door = NewController("Door");
            door.AddParameter("Open", AnimatorControllerParameterType.Trigger);
            AnimatorStateMachine dsm = door.layers[0].stateMachine;
            AnimatorState sClosed = dsm.AddState("Closed"); sClosed.motion = closed;
            AnimatorState sOpen = dsm.AddState("Open"); sOpen.motion = open;
            dsm.defaultState = sClosed;
            Transition(sClosed, sOpen, AnimatorConditionMode.If, 0f, "Open");
            animDoor = door;

            // Coin: spins. Key: spins and floats up and down.
            AnimationClip spin = Clip("Coin_Spin", true,
                Curve("Visual", "localEulerAnglesRaw.x", Constant(1.6f, 30f)),
                Curve("Visual", "localEulerAnglesRaw.y", AnimationCurve.Linear(0f, 0f, 1.6f, 360f)),
                Curve("Visual", "localEulerAnglesRaw.z", Constant(1.6f, 0f)));
            animCoin = SingleStateController("Coin", "Spin", spin);

            AnimationClip floatClip = Clip("Key_Float", true,
                Curve("Visual", "m_LocalPosition.y", Wave(2f, 1f, 1.3f)),
                Curve("Visual", "localEulerAnglesRaw.y", AnimationCurve.Linear(0f, 0f, 2f, 360f)));
            animKey = SingleStateController("Key", "Float", floatClip);
        }

        struct CurveInfo { public string path, property; public AnimationCurve curve; }

        static CurveInfo Curve(string path, string property, AnimationCurve curve)
        {
            return new CurveInfo { path = path, property = property, curve = curve };
        }

        static AnimationCurve Wave(float period, float from, float to)
        {
            AnimationCurve c = new AnimationCurve(
                new Keyframe(0f, from), new Keyframe(period * 0.5f, to), new Keyframe(period, from));
            for (int i = 0; i < c.length; i++) c.SmoothTangents(i, 0f);
            return c;
        }

        static AnimationCurve Constant(float length, float value)
        {
            return new AnimationCurve(new Keyframe(0f, value), new Keyframe(length, value));
        }

        static AnimationClip Clip(string name, bool loop, params CurveInfo[] curves)
        {
            AnimationClip clip = new AnimationClip { name = name };
            foreach (CurveInfo c in curves)
                AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve(c.path, typeof(Transform), c.property), c.curve);
            AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime = loop;
            AnimationUtility.SetAnimationClipSettings(clip, settings);
            WriteAsset(clip, $"{AnimDir}/{name}.anim");
            return clip;
        }

        static AnimatorController NewController(string name)
        {
            string path = $"{AnimDir}/{name}.controller";
            if (AssetDatabase.LoadAssetAtPath<Object>(path) != null) AssetDatabase.DeleteAsset(path);
            return AnimatorController.CreateAnimatorControllerAtPath(path);
        }

        static AnimatorController SingleStateController(string name, string stateName, AnimationClip clip)
        {
            AnimatorController c = NewController(name);
            AnimatorState s = c.layers[0].stateMachine.AddState(stateName);
            s.motion = clip;
            c.layers[0].stateMachine.defaultState = s;
            return c;
        }

        static void Transition(AnimatorState from, AnimatorState to, AnimatorConditionMode mode, float threshold, string parameter)
        {
            AnimatorStateTransition t = from.AddTransition(to);
            t.AddCondition(mode, threshold, parameter);
            t.hasExitTime = false;
            t.duration = 0.12f;
        }

        // ================================================================== DATA

        static void BuildData()
        {
            abilityDefinitions = new[]
            {
                Ability(AbilityType.SpeedBoost, "Speed Boost", "Run 60% faster for 5 seconds. Recharge: 12 s.", 10, 12f, 5f, 1.6f, iconSpeed),
                Ability(AbilityType.ExtraLife, "Extra Life", "Gain one extra life (max 3). Recharge: 45 s.", 20, 45f, 0f, 0f, iconLife),
                Ability(AbilityType.FreezeEnemies, "Freeze Enemies", "Freeze every enemy for 5 seconds. Frozen enemies are harmless. Recharge: 25 s.", 30, 25f, 5f, 0f, iconFreeze),
                Ability(AbilityType.EliminateEnemy, "Eliminate Enemy", "Destroy the closest enemy within 6 metres. Recharge: 35 s.", 40, 35f, 0f, 6f, iconEliminate),
            };
        }

        static AbilityDefinition Ability(AbilityType type, string displayName, string description, int cost, float cooldown, float duration, float power, Sprite icon)
        {
            AbilityDefinition a = ScriptableObject.CreateInstance<AbilityDefinition>();
            a.type = type;
            a.displayName = displayName;
            a.description = description;
            a.unlockCost = cost;
            a.cooldown = cooldown;
            a.duration = duration;
            a.power = power;
            a.icon = icon;
            WriteAsset(a, $"{DataDir}/Ability_{type}.asset");
            return a;
        }
    }
}
