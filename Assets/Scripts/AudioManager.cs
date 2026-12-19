using UnityEngine;

/// <summary>
/// Last Light - AudioManager
/// All sounds are generated in code (procedural audio): no audio files needed.
/// Each sound is built sample by sample from sine waves and filtered noise.
///
///  - Ambient: two slightly detuned low tones (they "beat" against each other) + soft noise, looping
///  - Footsteps: a noise burst with fast decay + a low thump
///  - Heartbeat: two thumps; speeds up and gets louder as GameManager.Danger rises
///  - Pickups, paper, locker, flashlight click, exit door rumble, chase stinger, scare, win chime
///
/// The manager watches the game state and plays the right sound when something changes.
/// </summary>
public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance { get; private set; }

    /// <summary>Creature sounds (3D sounds played from the creature's own AudioSource).</summary>
    public AudioClip monsterStep { get; private set; }
    public AudioClip monsterClick { get; private set; }
    public AudioClip monsterGrowl { get; private set; }

    private const int SR = 44100;

    private AudioClip wind, chirp, ring, slam;
    private AudioSource windSrc, ringSrc;
    private float chirpTimer = 3f;

    private AudioClip ambient, footstep, heartbeat, pickup, paper, locker, click, doorRumble, stinger, scare, win;
    private AudioSource ambientSrc, sfxSrc, stepSrc;

    private FirstPersonController player;
    private Flashlight flashlight;
    private ExitDoor exitDoor;

    private int lastFuses;
    private bool lastReading, lastHidden, lastFlashOn, doorPlayed;
    private float lastBattery, doorStartY, stepTimer, heartTimer;
    private GameState lastState = GameState.Playing;

    void Awake()
    {
        Instance = this;
        GenerateClips();

        ambientSrc = gameObject.AddComponent<AudioSource>();
        ambientSrc.clip = ambient;
        ambientSrc.loop = true;
        ambientSrc.volume = 0f;
        ambientSrc.spatialBlend = 0f;
        ambientSrc.Play();

        windSrc = gameObject.AddComponent<AudioSource>();       // daytime wind
        windSrc.clip = wind;
        windSrc.loop = true;
        windSrc.volume = 0f;
        windSrc.spatialBlend = 0f;
        windSrc.Play();

        ringSrc = gameObject.AddComponent<AudioSource>();       // ringing in the ears (knockout)
        ringSrc.clip = ring;
        ringSrc.loop = true;
        ringSrc.volume = 0f;
        ringSrc.spatialBlend = 0f;

        sfxSrc = gameObject.AddComponent<AudioSource>();
        sfxSrc.spatialBlend = 0f;
        sfxSrc.playOnAwake = false;

        stepSrc = gameObject.AddComponent<AudioSource>();
        stepSrc.spatialBlend = 0f;
        stepSrc.playOnAwake = false;
    }

    void Start()
    {
        player = FindFirstObjectByType<FirstPersonController>();
        flashlight = FindFirstObjectByType<Flashlight>();
        exitDoor = FindFirstObjectByType<ExitDoor>();

        if (exitDoor != null) doorStartY = exitDoor.transform.position.y;
        if (flashlight != null) { lastFlashOn = flashlight.IsOn; lastBattery = flashlight.Battery; }
    }

    void Update()
    {
        GameManager gm = GameManager.Instance;
        if (gm == null) return;
        float dt = Time.deltaTime;

        // ---- state changes ----
        if (gm.State != lastState)
        {
            if (gm.State == GameState.Won) sfxSrc.PlayOneShot(win, 0.8f);
            lastState = gm.State;
        }

        if (gm.FusesCollected > lastFuses) sfxSrc.PlayOneShot(pickup, 0.7f);
        lastFuses = gm.FusesCollected;

        if (gm.ReadingNote != lastReading) sfxSrc.PlayOneShot(paper, 0.7f);
        lastReading = gm.ReadingNote;

        if (gm.PlayerHidden != lastHidden) sfxSrc.PlayOneShot(locker, 0.8f);
        lastHidden = gm.PlayerHidden;

        if (flashlight != null)
        {
            if (flashlight.Battery > lastBattery + 5f) sfxSrc.PlayOneShot(pickup, 0.7f);   // battery pickup
            lastBattery = flashlight.Battery;

            if (flashlight.IsOn != lastFlashOn) sfxSrc.PlayOneShot(click, 0.8f);
            lastFlashOn = flashlight.IsOn;
        }

        if (exitDoor != null && exitDoor.PlayerOpening && !doorPlayed)
        {
            doorPlayed = true;
            sfxSrc.PlayOneShot(doorRumble, 0.9f);
        }

        // ---- ambience: daytime wind and birds outside, dark drone at night ----
        bool daytime = GameFlow.Phase == GamePhase.Menu || GameFlow.Phase == GamePhase.Morning;
        float droneTarget = daytime ? 0f : (gm.State == GameState.Playing ? 0.35f : 0.12f);
        ambientSrc.volume = Mathf.MoveTowards(ambientSrc.volume, droneTarget, 0.4f * dt);
        windSrc.volume = Mathf.MoveTowards(windSrc.volume, daytime ? 0.5f : 0f, 0.4f * dt);
        if (daytime)
        {
            chirpTimer -= dt;
            if (chirpTimer <= 0f)
            {
                sfxSrc.PlayOneShot(chirp, 0.12f);
                chirpTimer = Random.Range(2f, 6f);
            }
        }

        // ---- player footsteps (soft: the player is trying to be quiet) ----
        if (player != null && gm.State == GameState.Playing && player.CanMove && player.NoiseLevel > 0f)
        {
            stepTimer -= dt;
            if (stepTimer <= 0f)
            {
                float n = player.NoiseLevel;
                bool sprint = n >= 2f;
                bool sneak = n < 0.9f;
                stepSrc.pitch = Random.Range(0.85f, 1.05f) * (sneak ? 0.9f : 1f);
                stepSrc.PlayOneShot(footstep, sprint ? 0.5f : (sneak ? 0.08f : 0.22f));
                stepTimer = sprint ? 0.32f : (sneak ? 0.8f : 0.55f);
            }
        }
        else
        {
            stepTimer = 0.05f;
        }

        // ---- heartbeat gets faster and louder with danger ----
        float beat = Mathf.Max(gm.Danger, GameFlow.KnockoutAmount);
        if ((gm.State == GameState.Playing && beat > 0.25f))
        {
            heartTimer -= dt;
            if (heartTimer <= 0f)
            {
                sfxSrc.PlayOneShot(heartbeat, Mathf.Lerp(0.3f, 1f, beat));
                heartTimer = Mathf.Lerp(1.0f, 0.45f, beat);
            }
        }
        else
        {
            heartTimer = 0f;
        }
    }

    public void PlayChaseStinger() { if (sfxSrc != null) sfxSrc.PlayOneShot(stinger, 0.9f); }
    public void PlayScare() { if (sfxSrc != null) sfxSrc.PlayOneShot(scare, 1f); }
    public void PlayThud() { if (sfxSrc != null) sfxSrc.PlayOneShot(locker, 1f); }
    public void PlayDoorSlam() { if (sfxSrc != null) sfxSrc.PlayOneShot(slam, 1f); }

    /// <summary>Ringing in the ears: 0 = off, up to 1 = loud.</summary>
    public void SetRinging(float volume)
    {
        if (ringSrc == null) return;
        ringSrc.volume = volume;
        if (volume > 0.01f && !ringSrc.isPlaying) ringSrc.Play();
        if (volume <= 0.01f && ringSrc.isPlaying) ringSrc.Stop();
    }

    // =====================================================================
    // PROCEDURAL SOUND GENERATION
    // =====================================================================
    static float Noise() { return Random.Range(-1f, 1f); }
    static float Sin(float freq, float t) { return Mathf.Sin(2f * Mathf.PI * freq * t); }
    static float Thump(float t, float t0)
    {
        float x = t - t0;
        return x < 0f ? 0f : Sin(52f, x) * Mathf.Exp(-x * 16f);
    }

    static AudioClip Make(string name, float seconds, System.Func<float, float> gen)
    {
        int n = Mathf.CeilToInt(seconds * SR);
        float[] data = new float[n];
        for (int i = 0; i < n; i++) data[i] = Mathf.Clamp(gen(i / (float)SR), -1f, 1f);
        AudioClip clip = AudioClip.Create(name, n, 1, SR, false);
        clip.SetData(data, 0);
        return clip;
    }

    void GenerateClips()
    {
        // Ambient drone: 55 Hz and 58.25 Hz beat against each other (3.25 Hz wobble). Frequencies are
        // whole numbers of cycles in 4 seconds so the loop is seamless.
        float lpA = 0f;
        ambient = Make("ll_ambient", 4f, t =>
        {
            float mod = 0.75f + 0.25f * Sin(0.5f, t);
            float tone = 0.35f * Sin(55f, t) + 0.30f * Sin(58.25f, t) + 0.12f * Sin(110f, t) + 0.07f * Sin(164.75f, t);
            lpA += (Noise() - lpA) * 0.015f;
            return (tone * mod + lpA * 1.2f) * 0.6f;
        });

        float lpS = 0f;
        footstep = Make("ll_step", 0.22f, t =>
        {
            lpS += (Noise() - lpS) * 0.2f;
            return (lpS * 2.2f * Mathf.Exp(-t * 24f) + Sin(75f, t) * Mathf.Exp(-t * 30f) * 0.5f) * 0.45f;   // soft, the player creeps
        });

        // Creature: wet, skittering slap (very different from the player's soft dry steps)
        monsterStep = Make("ll_monster_step", 0.25f, t =>
        {
            float slap = Noise() * Mathf.Exp(-t * 60f) * 0.7f;
            float squelch = Mathf.Sin(2f * Mathf.PI * (260f * t - 700f * t * t)) * Mathf.Exp(-t * 18f) * 0.4f;
            return slap + squelch;
        });

        // Creature: a rapid "tk-tk-tk" tongue click, three ticks in a row
        monsterClick = Make("ll_monster_click", 0.3f, t =>
        {
            float sum = 0f;
            for (int i = 0; i < 3; i++)
            {
                float x = t - i * 0.085f;
                if (x < 0f) continue;
                float amp = 1f - i * 0.2f;
                sum += (Sin(2600f, x) * 0.6f + Sin(3900f, x) * 0.35f + Noise() * 0.3f) * Mathf.Exp(-x * 110f) * amp;
            }
            return sum * 0.8f;
        });

        // Creature: low wet growl
        float lpG = 0f;
        monsterGrowl = Make("ll_monster_growl", 1.5f, t =>
        {
            lpG += (Noise() - lpG) * 0.08f;
            float env = Mathf.Sin(Mathf.PI * Mathf.Clamp01(t / 1.5f));
            float f = 70f + 18f * Sin(5f, t);
            float rattle = 0.6f + 0.4f * Sin(28f, t);
            return (Mathf.Sin(2f * Mathf.PI * f * t) * 0.55f * rattle + lpG * 1.6f) * env;
        });

        heartbeat = Make("ll_heartbeat", 0.7f, t => 0.95f * (Thump(t, 0f) + 0.7f * Thump(t, 0.23f)));

        pickup = Make("ll_pickup", 0.4f, t =>
        {
            float phase = 2f * Mathf.PI * (700f * t + 625f * t * t);       // rising pitch 700 -> 1200 Hz
            return Mathf.Sin(phase) * Mathf.Exp(-t * 6f) * 0.5f + Mathf.Sin(2f * phase) * Mathf.Exp(-t * 8f) * 0.2f;
        });

        float lpP = 0f;
        paper = Make("ll_paper", 0.35f, t =>
        {
            lpP += (Noise() - lpP) * 0.5f;
            float highNoise = Noise() - lpP;
            float env = Mathf.Sin(Mathf.PI * t / 0.35f);
            return highNoise * 0.5f * env * (0.5f + 0.5f * Mathf.Abs(Sin(23f, t)));
        });

        locker = Make("ll_locker", 0.35f, t => Sin(70f, t) * Mathf.Exp(-t * 14f) * 0.9f + Noise() * Mathf.Exp(-t * 45f) * 0.3f);

        click = Make("ll_click", 0.05f, t => Noise() * Mathf.Exp(-t * 110f) * 0.7f + Sin(1900f, t) * Mathf.Exp(-t * 160f) * 0.3f);

        float lpD = 0f;
        doorRumble = Make("ll_door", 2.2f, t =>
        {
            lpD += (Noise() - lpD) * 0.01f;
            float env = Mathf.Sin(Mathf.PI * t / 2.2f);
            return (lpD * 4f + Sin(42f, t) * 0.4f) * env * 0.8f;
        });

        // Creature shriek when the hunt begins (rising screech with harmonics and noise)
        stinger = Make("ll_shriek", 1.3f, t =>
        {
            float env = Mathf.Min(1f, t / 0.04f) * Mathf.Exp(-t * 1.7f);
            float phase = 2f * Mathf.PI * (650f * t + 140f * t * t) + 5f * Sin(11f, t);
            float tone = Mathf.Sin(phase) + 0.5f * Mathf.Sin(2f * phase) + 0.25f * Mathf.Sin(3f * phase);
            return (tone * 0.35f + Noise() * 0.25f) * env;
        });

        scare = Make("ll_scare", 1.2f, t =>
            Noise() * Mathf.Exp(-t * 5f) * 0.9f + Sin(38f, t) * Mathf.Exp(-t * 3f) * 0.8f +
            Mathf.Sin(2f * Mathf.PI * (600f * t + 40f * Mathf.Sin(2f * Mathf.PI * 7f * t))) * Mathf.Exp(-t * 4f) * 0.4f);

        // Daytime wind: low-passed noise, one slow swell per loop
        float lpW = 0f;
        wind = Make("ll_wind", 4f, t =>
        {
            lpW += (Noise() - lpW) * 0.02f;
            return lpW * 3f * (0.6f + 0.4f * Sin(0.25f, t)) * 0.5f;
        });

        // Bird chirp: two quick rising-and-falling whistles
        chirp = Make("ll_chirp", 0.45f, t =>
        {
            float sum = 0f;
            for (int i = 0; i < 2; i++)
            {
                float x = t - i * 0.22f;
                if (x < 0f || x > 0.2f) continue;
                float phase = 2f * Mathf.PI * (3000f * x + 1500f * 0.2f / Mathf.PI * (1f - Mathf.Cos(Mathf.PI * x / 0.2f)));
                sum += Mathf.Sin(phase) * Mathf.Sin(Mathf.PI * x / 0.2f) * 0.5f;
            }
            return sum;
        });

        // Ringing in the ears
        ring = Make("ll_ring", 2.5f, t =>
        {
            float env = Mathf.Min(1f, t / 0.2f);
            return (Sin(3200f, t) * 0.25f + Sin(3250f, t) * 0.2f) * env;
        });

        // Heavy door slamming shut
        slam = Make("ll_slam", 1.0f, t => Noise() * Mathf.Exp(-t * 10f) * 0.9f + Sin(45f, t) * Mathf.Exp(-t * 5f) + Sin(90f, t) * Mathf.Exp(-t * 8f) * 0.5f);

        float[] notes = { 523.25f, 659.25f, 783.99f };
        win = Make("ll_win", 1.4f, t =>
        {
            float s = 0f;
            for (int i = 0; i < notes.Length; i++)
            {
                float x = t - i * 0.25f;
                if (x > 0f) s += Sin(notes[i], x) * Mathf.Exp(-x * 3f) * 0.3f;
            }
            return s;
        });
    }
}
