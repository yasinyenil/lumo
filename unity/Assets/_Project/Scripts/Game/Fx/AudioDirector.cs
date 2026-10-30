using System.Collections.Generic;
using System.Threading.Tasks;
using Lumo.Core;
using Lumo.Game.Flow;
using UnityEngine;

namespace Lumo.Game.Fx
{
    /// <summary>
    /// The game's sound (docs/09 "Ses"): one-shot effects pitched to the island's pentatonic scale (Sonify) and a
    /// three-layer island theme whose layers fade in as lamps light. Sounds come from the clip slots when a composer's
    /// files are assigned, otherwise from Synth. Theme layers are made off the main thread. Music and effects follow the
    /// player's settings; everything pauses with the app.
    /// </summary>
    public sealed class AudioDirector : MonoBehaviour
    {
        [Header("Optional recorded sounds (Synth makes placeholders for empty slots)")]
        [SerializeField] AudioClip tink;
        [SerializeField] AudioClip bell;
        [SerializeField] AudioClip pop;
        [SerializeField] AudioClip whoosh;
        [Tooltip("Index = island (0 = map). Each entry holds the three layers: pad, arpeggio, melody.")]
        [SerializeField] ThemeClips[] themes = new ThemeClips[0];

        [System.Serializable]
        public sealed class ThemeClips
        {
            public AudioClip pad;
            public AudioClip arpeggio;
            public AudioClip melody;
        }

        const int Voices = 8;
        const float LayerFade = 1.2f;
        const float MusicVolume = 0.8f;

        readonly AudioSource[] _voices = new AudioSource[Voices];
        readonly AudioSource[] _layers = new AudioSource[Sonify.LayerCount];
        readonly float[] _layerTarget = new float[Sonify.LayerCount];
        readonly Dictionary<int, AudioClip[]> _themes = new Dictionary<int, AudioClip[]>();
        int _next;
        int _island = -1;
        int _wantIsland = -1;
        int _layerCount = 2;
        float _musicFade = 1f;
        bool _music = true;

        /// <summary>Effects on (Settings.Sound).</summary>
        public bool SoundOn { get; set; } = true;

        /// <summary>Music on (Settings.Music); turning it off fades the theme out.</summary>
        public bool MusicOn
        {
            get => _music;
            set => _music = value;
        }

        void Awake()
        {
            for (int i = 0; i < Voices; i++) _voices[i] = Source("Voice " + i, false);
            for (int i = 0; i < _layers.Length; i++) _layers[i] = Source("Layer " + i, true);
            if (tink == null) tink = Clip("Tink", Synth.Tink());
            if (bell == null) bell = Clip("Bell", Synth.Bell());
            if (pop == null) pop = Clip("Pop", Synth.Pop());
            if (whoosh == null) whoosh = Clip("Whoosh", Synth.Whoosh());
        }

        AudioSource Source(string name, bool loop)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var s = go.AddComponent<AudioSource>();
            s.playOnAwake = false;
            s.loop = loop;
            s.spatialBlend = 0f;
            s.volume = loop ? 0f : 1f;
            return s;
        }

        static AudioClip Clip(string name, float[] samples)
        {
            var clip = AudioClip.Create(name, samples.Length, 1, Synth.Rate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        static void FreeSynthClip(AudioClip clip)
        {
            if (clip != null && clip.name.StartsWith("Synth ")) Destroy(clip);
        }

        // ---------------------------------------------------------------------------------------------- Effects

        void Play(AudioClip clip, float pitch = 1f, float volume = 1f, double delay = 0.0)
        {
            if (!SoundOn || clip == null) return;
            var v = _voices[_next];
            _next = (_next + 1) % Voices;
            v.Stop();
            v.clip = clip;
            v.pitch = pitch;
            v.volume = volume;
            if (delay > 0.0) v.PlayScheduled(AudioSettings.dspTime + delay);
            else v.Play();
        }

        static float Pitch(int midi) => Mathf.Pow(2f, (midi - Synth.BaseMidi) / 12f);

        /// <summary>A piece turned, moved or slid: a glass tink in the island's key.</summary>
        public void Tink(int island, int step = 2) => Play(tink, Pitch(Sonify.Root(island) + 12 + Sonify.Degree(step)), 0.8f);

        /// <summary>Undo: the same tink, lower.</summary>
        public void Undo(int island) => Play(tink, Pitch(Sonify.Root(island) + Sonify.Degree(2)), 0.6f);

        /// <summary>A target was satisfied: the color's note on the bell.</summary>
        public void Lit(int island, LightColor color) => Play(bell, Pitch(Sonify.Note(island, color)), 0.9f);

        /// <summary>Level solved: the five-note motif as a quick rising fanfare.</summary>
        public void Fanfare(int island)
        {
            for (int i = 0; i < 5; i++) Play(bell, Pitch(Sonify.Root(island) + 12 + Sonify.Degree(i)), 0.75f, i * 0.09);
            Play(bell, Pitch(Sonify.Root(island) + 24), 0.9f, 0.5);
        }

        /// <summary>The n-th star landing on the result card (three rising notes, docs/09).</summary>
        public void Star(int n) => Play(bell, Pitch(Sonify.Root(0) + 12 + Sonify.Degree(2 + n * 2)), 0.85f);

        public void UiPop() => Play(pop, 1f, 0.7f);

        public void Whoosh() => Play(whoosh, 1f, 0.8f);

        // ------------------------------------------------------------------------------------------------ Music

        /// <summary>Switches to an island's theme (0 = map and menus); the old theme fades out first.</summary>
        public void Theme(int island)
        {
            if (island == _wantIsland) return;
            _wantIsland = island;
            if (!_themes.ContainsKey(island)) _ = Load(island);
        }

        /// <summary>How many theme layers play (Sonify.Layers).</summary>
        public void SetLayers(int count) => _layerCount = Mathf.Clamp(count, 1, Sonify.LayerCount);

        async Task Load(int island)
        {
            _themes[island] = null; // loading
            var recorded = island < themes.Length ? themes[island] : null;
            var clips = new AudioClip[Sonify.LayerCount];
            if (recorded != null && recorded.pad != null && recorded.arpeggio != null && recorded.melody != null)
            {
                clips[0] = recorded.pad;
                clips[1] = recorded.arpeggio;
                clips[2] = recorded.melody;
            }
            else
            {
                // A few hundred milliseconds of math: off the main thread, then the clips on it.
                float[][] data;
                try
                {
                    data = await Task.Run(() =>
                    {
                        var layers = new float[Sonify.LayerCount][];
                        for (int l = 0; l < layers.Length; l++) layers[l] = Synth.ThemeLayer(island, l);
                        return layers;
                    });
                }
                catch (System.Exception e)
                {
                    // No music is fine; a broken screen is not (CLAUDE.md rule 3).
                    Debug.LogException(e);
                    _themes.Remove(island);
                    return;
                }
                if (this == null) return;
                for (int l = 0; l < clips.Length; l++) clips[l] = Clip($"Synth Theme {island}.{l}", data[l]);
            }
            _themes[island] = clips;

            // Keep the map theme and the current island only (each synth theme is a few MB).
            var drop = new List<int>();
            foreach (var kv in _themes)
                if (kv.Key != 0 && kv.Key != island && kv.Key != _island && kv.Value != null) drop.Add(kv.Key);
            foreach (int k in drop)
            {
                foreach (var c in _themes[k]) FreeSynthClip(c);
                _themes.Remove(k);
            }
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;

            // Changing theme: fade the old one out, then start every layer of the new one on the same DSP tick.
            bool switching = _wantIsland != _island;
            _musicFade = Mathf.MoveTowards(_musicFade, switching || !_music ? 0f : 1f, dt / LayerFade);
            if (switching && _musicFade <= 0f && _themes.TryGetValue(_wantIsland, out var clips) && clips != null)
            {
                _island = _wantIsland;
                double start = AudioSettings.dspTime + 0.1;
                for (int l = 0; l < _layers.Length; l++)
                {
                    _layers[l].Stop();
                    _layers[l].clip = clips[l];
                    _layers[l].volume = 0f;
                    _layers[l].PlayScheduled(start);
                }
            }

            for (int l = 0; l < _layers.Length; l++)
            {
                _layerTarget[l] = l < _layerCount ? MusicVolume : 0f;
                var s = _layers[l];
                float want = _layerTarget[l] * _musicFade;
                if (!Mathf.Approximately(s.volume, want)) s.volume = Mathf.MoveTowards(s.volume, want, dt / LayerFade);
            }
        }

        void OnApplicationPause(bool paused) => AudioListener.pause = paused;
    }
}
