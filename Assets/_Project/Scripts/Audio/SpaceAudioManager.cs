using UnityEngine;

/// <summary>
/// Generates procedural click-free space audio clips at startup and manages
/// ambient music, engine hum, afterburner boost ignition/loop, scanning, beacon pings, collisions, and UI chimes.
/// </summary>
public class SpaceAudioManager : MonoBehaviour
{
    public static SpaceAudioManager Instance { get; private set; }

    AudioSource _musicSource;
    AudioSource _engineSource;
    AudioSource _boostLoopSource;
    AudioSource _scanSource;
    AudioSource _sfxSource;

    AudioClip _ambientClip;
    AudioClip _engineClip;
    AudioClip _boostIgniteClip;
    AudioClip _boostLoopClip;
    AudioClip _scanClip;
    AudioClip _chimeClip;
    AudioClip _clickClip;
    AudioClip _pingClip;
    AudioClip _thudClip;

    bool _isPaused;
    float _targetEngineVol;
    float _targetEnginePitch = 0.8f;
    float _targetBoostLoopVol;
    float _targetBoostLoopPitch = 1.0f;

    const int SampleRate = 44100;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        BuildSources();
        GenerateClips();
        ApplyVolumes();

        GameSettings.OnSettingsChanged += ApplyVolumes;
    }

    void OnDestroy()
    {
        GameSettings.OnSettingsChanged -= ApplyVolumes;
        if (Instance == this) Instance = null;
    }

    void Start()
    {
        if (_musicSource && _ambientClip)
        {
            _musicSource.clip = _ambientClip;
            _musicSource.Play();
        }
        if (_engineSource && _engineClip)
        {
            _engineSource.clip = _engineClip;
            _engineSource.Play();
        }
        if (_boostLoopSource && _boostLoopClip)
        {
            _boostLoopSource.clip = _boostLoopClip;
            _boostLoopSource.volume = 0f;
            _boostLoopSource.Play();
        }
    }

    void Update()
    {
        float duck = _isPaused ? 0.45f : 1f;
        float sfxScale = GameSettings.SfxVolume * duck;

        if (_engineSource != null)
        {
            _engineSource.volume = Mathf.Lerp(_engineSource.volume, _targetEngineVol * sfxScale, Time.unscaledDeltaTime * 8f);
            _engineSource.pitch = Mathf.Lerp(_engineSource.pitch, _targetEnginePitch, Time.unscaledDeltaTime * 6f);
        }

        if (_boostLoopSource != null)
        {
            _boostLoopSource.volume = Mathf.Lerp(_boostLoopSource.volume, _targetBoostLoopVol * sfxScale, Time.unscaledDeltaTime * 7f);
            _boostLoopSource.pitch = Mathf.Lerp(_boostLoopSource.pitch, _targetBoostLoopPitch, Time.unscaledDeltaTime * 5f);
        }
    }

    void BuildSources()
    {
        _musicSource = CreateSource("MusicSource", true, 0f);
        _engineSource = CreateSource("EngineSource", true, 0f);
        _boostLoopSource = CreateSource("BoostLoopSource", true, 0f);
        _scanSource = CreateSource("ScanSource", true, 0f);
        _sfxSource = CreateSource("SfxSource", false, 0f);
    }

    AudioSource CreateSource(string label, bool loop, float spatialBlend)
    {
        var child = new GameObject(label);
        child.transform.SetParent(transform, false);
        var src = child.AddComponent<AudioSource>();
        src.loop = loop;
        src.playOnAwake = false;
        src.spatialBlend = spatialBlend;
        return src;
    }

    public void SetPaused(bool paused)
    {
        _isPaused = paused;
        ApplyVolumes();
    }

    public void ApplyVolumes()
    {
        float duck = _isPaused ? 0.5f : 1f;
        if (_musicSource) _musicSource.volume = GameSettings.MusicVolume * 0.42f * duck;
        if (_sfxSource) _sfxSource.volume = GameSettings.SfxVolume;
        if (_scanSource && _scanSource.isPlaying) _scanSource.volume = GameSettings.SfxVolume * 0.35f * duck;
    }

    public void SetEngineState(float normalizedSpeed, bool boosting, bool controlsActive)
    {
        if (!controlsActive)
        {
            _targetEngineVol = 0.04f;
            _targetEnginePitch = 0.7f;
            _targetBoostLoopVol = 0f;
            _targetBoostLoopPitch = 0.9f;
            return;
        }

        _targetEngineVol = Mathf.Lerp(0.08f, boosting ? 0.46f : 0.34f, Mathf.Clamp01(normalizedSpeed));
        _targetEnginePitch = Mathf.Lerp(0.75f, boosting ? 1.48f : 1.22f, Mathf.Clamp01(normalizedSpeed));
        _targetBoostLoopVol = boosting ? 0.46f : 0f;
        _targetBoostLoopPitch = boosting ? Mathf.Lerp(0.95f, 1.22f, Mathf.Clamp01(normalizedSpeed)) : 0.85f;
    }

    public void SetScanning(bool active, float progress)
    {
        if (_scanSource == null || _scanClip == null) return;
        if (active)
        {
            if (!_scanSource.isPlaying)
            {
                _scanSource.clip = _scanClip;
                _scanSource.Play();
            }
            _scanSource.volume = GameSettings.SfxVolume * 0.35f * (_isPaused ? 0.3f : 1f);
            _scanSource.pitch = Mathf.Lerp(0.85f, 1.45f, progress);
        }
        else if (_scanSource.isPlaying)
        {
            _scanSource.Stop();
        }
    }

    public void PlayBoost() => PlayOneShot(_boostIgniteClip, 0.65f, Random.Range(0.96f, 1.04f));
    public void PlayMissionComplete() => PlayOneShot(_chimeClip, 0.7f, 1f);
    public void PlayUiClick() => PlayOneShot(_clickClip, 0.45f, Random.Range(0.94f, 1.06f));
    public void PlayCollision() => PlayOneShot(_thudClip, 0.65f, Random.Range(0.9f, 1.1f));

    public void PlayBeaconPing(float signalStrength)
    {
        float vol = Mathf.Lerp(0.18f, 0.55f, signalStrength);
        float pitch = Mathf.Lerp(0.82f, 1.38f, signalStrength);
        PlayOneShot(_pingClip, vol, pitch);
    }

    void PlayOneShot(AudioClip clip, float volume, float pitch)
    {
        if (_sfxSource == null || clip == null) return;
        _sfxSource.pitch = pitch;
        _sfxSource.PlayOneShot(clip, volume * GameSettings.SfxVolume);
    }

    void GenerateClips()
    {
        _ambientClip = CreateAmbientSpace(8.0f);
        _engineClip = CreateEngineHum(2.5f);
        _boostIgniteClip = CreateBoostIgnite(1.35f);
        _boostLoopClip = CreateBoostLoop(2.5f);
        _scanClip = CreateScanPulse(1.5f);
        _chimeClip = CreateMajorChime();
        _clickClip = CreateUiClick();
        _pingClip = CreateBeaconPing();
        _thudClip = CreateCollisionThud();
    }

    static AudioClip CreateAmbientSpace(float duration)
    {
        int len = Mathf.RoundToInt(SampleRate * duration);
        var data = new float[len];
        var rng = new System.Random(42);
        float brown = 0f;
        float lp = 0f;

        for (int i = 0; i < len; i++)
        {
            float t = i / (float)SampleRate;
            float phase = t / duration;
            float white = (float)(rng.NextDouble() * 2.0 - 1.0);
            brown = Mathf.Clamp(brown * 0.995f + white * 0.025f, -1f, 1f);
            lp += (brown - lp) * 0.015f;

            float drone = Mathf.Sin(2f * Mathf.PI * 55f * t) * 0.16f
                        + Mathf.Sin(2f * Mathf.PI * 82.5f * t) * 0.09f
                        + Mathf.Sin(2f * Mathf.PI * 110f * t) * 0.06f;
            float swell = 0.65f + 0.35f * Mathf.Sin(2f * Mathf.PI * phase);
            data[i] = Mathf.Clamp((lp * 0.45f + drone * swell) * 0.55f, -0.95f, 0.95f);
        }

        CrossfadeLoop(data, SampleRate / 10);
        return MakeClip("Proc_AmbientSpace", data);
    }

    static AudioClip CreateEngineHum(float duration)
    {
        int len = Mathf.RoundToInt(SampleRate * duration);
        var data = new float[len];
        var rng = new System.Random(101);
        float lp = 0f;
        for (int i = 0; i < len; i++)
        {
            float t = i / (float)SampleRate;
            float noise = (float)(rng.NextDouble() * 2.0 - 1.0);
            lp += (noise - lp) * 0.04f;
            float sub = Mathf.Sin(2f * Mathf.PI * 64f * t) * 0.35f
                      + Mathf.Sin(2f * Mathf.PI * 128f * t) * 0.15f;
            data[i] = Mathf.Clamp((sub + lp * 0.45f) * 0.6f, -0.95f, 0.95f);
        }
        CrossfadeLoop(data, SampleRate / 20);
        return MakeClip("Proc_EngineHum", data);
    }

    static AudioClip CreateBoostIgnite(float duration)
    {
        int len = Mathf.RoundToInt(SampleRate * duration);
        var data = new float[len];
        var rng = new System.Random(202);
        float lp = 0f;
        float hp = 0f;
        float phase1 = 0f;
        float phase2 = 0f;

        for (int i = 0; i < len; i++)
        {
            float t = i / (float)SampleRate;
            float u = i / (float)len;
            float noise = (float)(rng.NextDouble() * 2.0 - 1.0);

            // Sub-bass plasma ignition punch (115 -> 38 Hz)
            float subFreq = Mathf.Lerp(115f, 38f, Mathf.Pow(u, 0.35f));
            phase1 += 2f * Mathf.PI * subFreq / SampleRate;
            float subPunch = Mathf.Sin(phase1) * Mathf.Exp(-t * 4.2f) * 0.65f;

            // Sci-fi turbine spin-up harmonic (150 -> 520 Hz)
            float turbFreq = Mathf.Lerp(150f, 520f, 1f - Mathf.Exp(-u * 4.5f));
            phase2 += 2f * Mathf.PI * turbFreq / SampleRate;
            float turbine = (Mathf.Sin(phase2) * 0.25f + Mathf.Sin(phase2 * 1.5f) * 0.14f) * Mathf.Sin(u * Mathf.PI);

            // Resonant jet exhaust roar
            float cutoff = Mathf.Lerp(0.04f, 0.34f, Mathf.Sin(u * Mathf.PI));
            lp += (noise - lp) * cutoff;
            hp = lp - hp * 0.15f;
            float roarEnv = Mathf.Clamp01(t / 0.04f) * Mathf.Pow(1f - u, 0.65f);

            data[i] = Mathf.Clamp((subPunch + turbine + hp * 0.75f * roarEnv) * 0.85f, -0.95f, 0.95f);
        }

        ApplyFade(data, 0.005f);
        return MakeClip("Proc_BoostIgnite", data);
    }

    static AudioClip CreateBoostLoop(float duration)
    {
        int len = Mathf.RoundToInt(SampleRate * duration);
        var data = new float[len];
        var rng = new System.Random(255);
        float lp = 0f;
        float lp2 = 0f;

        for (int i = 0; i < len; i++)
        {
            float t = i / (float)SampleRate;
            float noise = (float)(rng.NextDouble() * 2.0 - 1.0);
            lp += (noise - lp) * 0.12f;
            lp2 += (lp - lp2) * 0.18f;

            // Seamless resonant ion afterburner hum (integer cycles over 2.5s)
            float mod = 0.85f + 0.15f * Mathf.Sin(2f * Mathf.PI * 1.6f * t);
            float ion = Mathf.Sin(2f * Mathf.PI * 140f * t) * 0.22f
                      + Mathf.Sin(2f * Mathf.PI * 210f * t) * 0.14f
                      + Mathf.Sin(2f * Mathf.PI * 420f * t) * 0.07f;
            float sub = Mathf.Sin(2f * Mathf.PI * 56f * t) * 0.28f;

            data[i] = Mathf.Clamp((sub + ion * mod + lp2 * 0.65f) * 0.72f, -0.95f, 0.95f);
        }

        CrossfadeLoop(data, SampleRate / 16);
        return MakeClip("Proc_BoostLoop", data);
    }

    static AudioClip CreateScanPulse(float duration)
    {
        int len = Mathf.RoundToInt(SampleRate * duration);
        var data = new float[len];
        for (int i = 0; i < len; i++)
        {
            float t = i / (float)SampleRate;
            float u = t / duration;
            float freq = 440f + 160f * Mathf.Sin(2f * Mathf.PI * u);
            float pulse = 0.55f + 0.45f * Mathf.Sin(2f * Mathf.PI * 4f * t);
            data[i] = Mathf.Sin(2f * Mathf.PI * freq * t) * 0.3f * pulse;
        }
        CrossfadeLoop(data, SampleRate / 20);
        return MakeClip("Proc_ScanPulse", data);
    }

    static AudioClip CreateMajorChime()
    {
        float[] notes = { 523.25f, 659.25f, 783.99f, 987.77f };
        float noteStep = 0.10f;
        float totalDur = notes.Length * noteStep + 0.45f;
        int len = Mathf.RoundToInt(SampleRate * totalDur);
        var data = new float[len];

        for (int n = 0; n < notes.Length; n++)
        {
            int start = Mathf.RoundToInt(n * noteStep * SampleRate);
            int noteLen = Mathf.RoundToInt(0.45f * SampleRate);
            for (int i = 0; i < noteLen && (start + i) < len; i++)
            {
                float lt = i / (float)SampleRate;
                float env = Mathf.Exp(-lt * 6.5f) * Mathf.Clamp01(lt / 0.008f);
                float sig = Mathf.Sin(2f * Mathf.PI * notes[n] * lt) * 0.30f
                          + Mathf.Sin(2f * Mathf.PI * notes[n] * 2f * lt) * 0.08f;
                data[start + i] += sig * env;
            }
        }
        for (int i = 0; i < len; i++) data[i] = Mathf.Clamp(data[i], -0.95f, 0.95f);
        ApplyFade(data, 0.005f);
        return MakeClip("Proc_MissionChime", data);
    }

    static AudioClip CreateUiClick()
    {
        float dur = 0.025f;
        int len = Mathf.RoundToInt(SampleRate * dur);
        var data = new float[len];
        for (int i = 0; i < len; i++)
        {
            float t = i / (float)SampleRate;
            float env = Mathf.Exp(-t * 160f);
            data[i] = (Mathf.Sin(2f * Mathf.PI * 1150f * t) * 0.5f + Mathf.Sin(2f * Mathf.PI * 1900f * t) * 0.25f) * env;
        }
        ApplyFade(data, 0.003f);
        return MakeClip("Proc_UiClick", data);
    }

    static AudioClip CreateBeaconPing()
    {
        float dur = 0.35f;
        int len = Mathf.RoundToInt(SampleRate * dur);
        var data = new float[len];
        for (int i = 0; i < len; i++)
        {
            float t = i / (float)SampleRate;
            float env = Mathf.Exp(-t * 10f) * Mathf.Clamp01(t / 0.006f);
            data[i] = Mathf.Sin(2f * Mathf.PI * 1046.5f * t) * 0.45f * env;
        }
        ApplyFade(data, 0.005f);
        return MakeClip("Proc_BeaconPing", data);
    }

    static AudioClip CreateCollisionThud()
    {
        float dur = 0.32f;
        int len = Mathf.RoundToInt(SampleRate * dur);
        var data = new float[len];
        var rng = new System.Random(303);
        float lp = 0f;
        for (int i = 0; i < len; i++)
        {
            float t = i / (float)SampleRate;
            float env = Mathf.Exp(-t * 14f);
            float noise = (float)(rng.NextDouble() * 2.0 - 1.0);
            lp += (noise - lp) * 0.06f;
            float thump = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(110f, 38f, t / dur) * t);
            data[i] = Mathf.Clamp((thump * 0.7f + lp * 0.5f) * env, -0.95f, 0.95f);
        }
        ApplyFade(data, 0.004f);
        return MakeClip("Proc_CollisionThud", data);
    }

    static void ApplyFade(float[] data, float fadeSeconds)
    {
        int fadeSamples = Mathf.Min(data.Length / 4, Mathf.RoundToInt(fadeSeconds * SampleRate));
        for (int i = 0; i < fadeSamples; i++)
        {
            float w = i / (float)fadeSamples;
            data[i] *= w;
            data[data.Length - 1 - i] *= w;
        }
    }

    static void CrossfadeLoop(float[] data, int overlap)
    {
        overlap = Mathf.Min(overlap, data.Length / 4);
        for (int i = 0; i < overlap; i++)
        {
            float t = i / (float)overlap;
            float mixed = Mathf.Lerp(data[data.Length - overlap + i], data[i], t);
            data[i] = mixed;
        }
    }

    static AudioClip MakeClip(string clipName, float[] samples)
    {
        var clip = AudioClip.Create(clipName, samples.Length, 1, SampleRate, false);
        clip.SetData(samples, 0);
        return clip;
    }
}
