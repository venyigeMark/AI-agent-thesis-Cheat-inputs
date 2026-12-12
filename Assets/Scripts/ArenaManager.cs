using System;
using UnityEngine;

/// <summary>
/// Egy pálya-példány "agya". Az Arena prefab gyökerén van.
/// Kezeli az epizód elejét/végét és értesíti a (későbbi) ágenseket.
/// Tanításnál 8-16 Arena példány fut egymás mellett, mindegyik a sajátját kezeli.
/// </summary>
public class ArenaManager : MonoBehaviour
{
    [Header("Pálya elemei (az Arena prefabon belül)")]
    public ThiefBot thief;
    public Transform trophy;
    public Transform trophyStand;          // ide kerül vissza a trófea reset-kor
    public Transform exitPoint;
    public Transform[] thiefSpawnPoints;   // a tolvaj ezek egyikéről indul
    public Transform[] guardSpawnPoints;   // az őr(ök) ezek egyikéről indul(nak)

    [Header("Epizód")]
    [Tooltip("Ha ennyi idő alatt nem történik semmi, döntetlen és reset")]
    public float maxEpisodeSeconds = 60f;
    [Tooltip("Ágensek nélküli teszteléshez: magától újraindul az epizód")]
    public bool autoResetWithoutAgents = true;

    // Az ágensek (Warden, Pályamester) erre iratkoznak fel a reward-okhoz.
    public event Action TrophyPickedUp;
    public event Action TrophyStolen;
    public event Action ThiefCaught;
    public event Action EpisodeTimedOut;

    public float EpisodeTime { get; private set; }
    public bool EpisodeRunning { get; private set; }

    void Start()
    {
        thief.arena = this;
        if (autoResetWithoutAgents) ResetArena();
    }

    /// <summary>
    /// Mindent alaphelyzetbe állít. Később a WardenAgent.OnEpisodeBegin() hívja.
    /// </summary>
    public void ResetArena()
    {
        // Trófea vissza a helyére
        trophy.SetParent(trophyStand.parent, true);
        trophy.position = trophyStand.position;
        trophy.gameObject.SetActive(true);

        // Tolvaj véletlenszerű spawn-ra
        var spawn = thiefSpawnPoints[UnityEngine.Random.Range(0, thiefSpawnPoints.Length)];
        thief.ResetBot(spawn.position); 

        EpisodeTime = 0f;
        EpisodeRunning = true;
    }

    /// <summary>Véletlen őr-spawnpont (a WardenAgent használja).</summary>
    public Transform GetRandomGuardSpawn() =>
        guardSpawnPoints[UnityEngine.Random.Range(0, guardSpawnPoints.Length)];

    void Update()
    {
        if (!EpisodeRunning) return;
        EpisodeTime += Time.deltaTime;
        if (EpisodeTime >= maxEpisodeSeconds)
        {
            EndEpisode("időtúllépés");
            EpisodeTimedOut?.Invoke();
        }
    }

    public void OnTrophyPickedUp()
    {
        // A trófea a tolvajjal mozog
        trophy.SetParent(thief.transform, true);
        trophy.localPosition = new Vector3(0f, 1.5f, 0f);
        TrophyPickedUp?.Invoke();
    }

    public void OnTrophyStolen()
    {
        EndEpisode("ellopták a trófeát");
        TrophyStolen?.Invoke();
    }

    public void OnThiefCaught()
    {
        EndEpisode("elkapták a tolvajt");
        ThiefCaught?.Invoke();
    }

    void EndEpisode(string reason)
    {
        if (!EpisodeRunning) return;
        EpisodeRunning = false;
        Debug.Log($"[{name}] Epizód vége: {reason} ({EpisodeTime:F1} s)");

        // Amíg nincsenek ágensek, magunk indítjuk újra.
        // Ha már van WardenAgent, ő hívja az EndEpisode()-ot, és az OnEpisodeBegin() a ResetArena()-t.
        if (autoResetWithoutAgents) ResetArena();
    }
}
