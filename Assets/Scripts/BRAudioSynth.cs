using UnityEngine;

namespace BlazeRoyale
{
    public class BRAudioSynth : MonoBehaviour
    {
        public static BRAudioSynth Instance { get; private set; }

        private AudioSource[] _pool;
        private int _poolIdx;
        private AudioClip _arShot;
        private AudioClip _shotgunShot;
        private AudioClip _sniperShot;
        private AudioClip _hitTick;
        private AudioClip _headshotChime;
        private AudioClip _reloadClick;
        private AudioClip _glooDeploy;
        private AudioClip _healChime;
        private AudioClip _explosion;
        private AudioClip _booyah;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            _pool = new AudioSource[14];
            for (int i = 0; i < _pool.Length; i++)
            {
                AudioSource src = gameObject.AddComponent<AudioSource>();
                src.playOnAwake = false;
                src.spatialBlend = 0f;
                _pool[i] = src;
            }

            _arShot = MakeGunshot("ar_shot", 0.14f, 190f, 38f);
            _shotgunShot = MakeGunshot("sg_shot", 0.24f, 115f, 22f);
            _sniperShot = MakeGunshot("sn_shot", 0.30f, 240f, 18f);
            _hitTick = MakeTone("hit", 0.06f, 1150f, 1550f, false);
            _headshotChime = MakeTone("headshot", 0.14f, 1450f, 2100f, true);
            _reloadClick = MakeTone("reload", 0.09f, 520f, 340f, false);
            _glooDeploy = MakeTone("gloo", 0.20f, 260f, 680f, true);
            _healChime = MakeTone("heal", 0.28f, 520f, 880f, true);
            _explosion = MakeGunshot("boom", 0.55f, 75f, 8f);
            _booyah = MakeFanfare();
        }

        public void PlayWeapon(WeaponType type, float volume = 0.55f)
        {
            switch (type)
            {
                case WeaponType.Shotgun: Play(_shotgunShot, volume, Random.Range(0.94f, 1.04f)); break;
                case WeaponType.Sniper: Play(_sniperShot, volume * 1.1f, Random.Range(0.96f, 1.03f)); break;
                default: Play(_arShot, volume, Random.Range(0.95f, 1.07f)); break;
            }
        }

        public void PlayHit(bool headshot)
        {
            Play(headshot ? _headshotChime : _hitTick, headshot ? 0.65f : 0.45f, 1f);
        }

        public void PlayReload() => Play(_reloadClick, 0.45f, 1f);
        public void PlayGloo() => Play(_glooDeploy, 0.55f, 1f);
        public void PlayHeal() => Play(_healChime, 0.45f, 1f);
        public void PlayExplosion(float dist)
        {
            float vol = Mathf.Clamp01(1f - dist / 90f) * 0.85f;
            if (vol > 0.03f) Play(_explosion, vol, Random.Range(0.9f, 1.05f));
        }
        public void PlayBooyah() => Play(_booyah, 0.7f, 1f);

        private void Play(AudioClip clip, float volume, float pitch)
        {
            if (clip == null || _pool == null) return;
            AudioSource src = _pool[_poolIdx];
            _poolIdx = (_poolIdx + 1) % _pool.Length;
            src.pitch = pitch;
            src.volume = volume;
            src.PlayOneShot(clip);
        }

        private AudioClip MakeGunshot(string name, float dur, float punchFreq, float decay)
        {
            int sr = 22050;
            int samples = Mathf.CeilToInt(sr * dur);
            float[] data = new float[samples];
            System.Random rng = new System.Random(name.GetHashCode());
            for (int i = 0; i < samples; i++)
            {
                float t = i / (float)sr;
                float env = Mathf.Exp(-decay * t);
                float noise = (float)(rng.NextDouble() * 2.0 - 1.0);
                float thump = Mathf.Sin(2f * Mathf.PI * punchFreq * Mathf.Exp(-14f * t) * t);
                data[i] = Mathf.Clamp((noise * 0.72f + thump * 0.55f) * env, -1f, 1f);
            }
            AudioClip clip = AudioClip.Create(name, samples, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }

        private AudioClip MakeTone(string name, float dur, float fStart, float fEnd, bool chord)
        {
            int sr = 22050;
            int samples = Mathf.CeilToInt(sr * dur);
            float[] data = new float[samples];
            for (int i = 0; i < samples; i++)
            {
                float u = i / (float)samples;
                float t = i / (float)sr;
                float freq = Mathf.Lerp(fStart, fEnd, u);
                float env = Mathf.Sin(u * Mathf.PI);
                float s = Mathf.Sin(2f * Mathf.PI * freq * t);
                if (chord) s = (s + 0.5f * Mathf.Sin(2f * Mathf.PI * freq * 1.5f * t)) * 0.7f;
                data[i] = s * env * 0.75f;
            }
            AudioClip clip = AudioClip.Create(name, samples, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }

        private AudioClip MakeFanfare()
        {
            int sr = 22050;
            float dur = 0.75f;
            int samples = Mathf.CeilToInt(sr * dur);
            float[] data = new float[samples];
            float[] notes = { 523.25f, 659.25f, 783.99f, 1046.5f };
            for (int i = 0; i < samples; i++)
            {
                float u = i / (float)samples;
                float t = i / (float)sr;
                int n = Mathf.Clamp(Mathf.FloorToInt(u * notes.Length), 0, notes.Length - 1);
                float localU = (u * notes.Length) - n;
                float env = Mathf.Sin(localU * Mathf.PI);
                data[i] = Mathf.Sin(2f * Mathf.PI * notes[n] * t) * env * 0.65f;
            }
            AudioClip clip = AudioClip.Create("booyah", samples, 1, sr, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}