using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// Szkriptelt (nem tanuló) tolvaj: elmegy a trófeához, felveszi, majd a kijárathoz megy.
/// Tanításkor ez játszik az őrök ellen, felgyorsított időben.
/// </summary>
[RequireComponent(typeof(NavMeshAgent))]
[RequireComponent(typeof(CheatController))]
public class ThiefBot : MonoBehaviour
{
    public enum State { GoingToTrophy, Escaping, Done }

    [Header("Hivatkozások (az ArenaManager állítja be)")]
    public ArenaManager arena;

    [Header("Viselkedés")]
    public float pickupDistance = 1.2f;
    public float exitDistance = 1.5f;
    [Tooltip("Ennyi másodpercenként újratervez (ha pl. ajtó záródik)")]
    public float repathInterval = 0.5f;

    [Header("Csalások tanításhoz")]
    public bool randomCheatsEachEpisode = false;
    [Range(0f, 1f)] public float cheatChance = 0.5f;
    public float maxSpeedMultiplier = 3f;
    public bool allowInvisible = true;

    public State CurrentState { get; private set; }
    public bool HasTrophy => CurrentState == State.Escaping;

    NavMeshAgent agent;
    CheatController cheats;
    float repathTimer;

    void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        cheats = GetComponent<CheatController>();
    }

    /// <summary>Az ArenaManager hívja epizód elején.</summary>
    public void ResetBot(Vector3 spawnPos)
    {
        agent.Warp(spawnPos);   // NavMesh-en teleportál (sima transform.position helyett!)
        CurrentState = State.GoingToTrophy;
        repathTimer = 0f;

        if (randomCheatsEachEpisode)
            cheats.RandomizeCheats(cheatChance, maxSpeedMultiplier, allowInvisible);
        else
            cheats.ResetCheats();
    }

    void Update()
    {
        if (arena == null || CurrentState == State.Done) return;

        repathTimer -= Time.deltaTime;
        Vector3 target = CurrentState == State.GoingToTrophy
            ? arena.trophy.position
            : arena.exitPoint.position;

        if (repathTimer <= 0f)
        {
            agent.SetDestination(target);
            repathTimer = repathInterval;
        }

        float dist = Vector3.Distance(transform.position, target);

        if (CurrentState == State.GoingToTrophy && dist < pickupDistance)
        {
            CurrentState = State.Escaping;
            arena.OnTrophyPickedUp();
            repathTimer = 0f;
        }
        else if (CurrentState == State.Escaping && dist < exitDistance)
        {
            CurrentState = State.Done;
            arena.OnTrophyStolen();
        }
    }

    /// <summary>Az őr hívja, ha elkapta (később a WardenAgent-ből).</summary>
    public void GetCaught()
    {
        if (CurrentState == State.Done) return;
        CurrentState = State.Done;
        agent.ResetPath();
        arena.OnThiefCaught();
    }
}
