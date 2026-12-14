using System;
using UnityEngine;


public class ArenaManager : MonoBehaviour
{
    [Header("Pálya elemei (az Arena prefabon belül)")]
    public ThiefBot thief;
    public Transform trophy;
    public Transform trophyStand;          
    public Transform exitPoint;
    public Transform[] thiefSpawnPoints;   
    public Transform[] guardSpawnPoints;   

    [Header("Epizód")]
    [Tooltip("Ha ennyi idő alatt nem történik semmi, döntetlen és reset")]
    public float maxEpisodeSeconds = 60f;
    [Tooltip("Ágensek nélküli teszteléshez: magától újraindul az epizód")]
    public bool autoResetWithoutAgents = true;

    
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

    
    public void ResetArena()
    {
        
        trophy.SetParent(trophyStand.parent, true);
        trophy.position = trophyStand.position;
        trophy.gameObject.SetActive(true);

        
        var spawn = thiefSpawnPoints[UnityEngine.Random.Range(0, thiefSpawnPoints.Length)];
        thief.ResetBot(spawn.position); 

        EpisodeTime = 0f;
        EpisodeRunning = true;
    }

    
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

        
        if (autoResetWithoutAgents) ResetArena();
    }
}
