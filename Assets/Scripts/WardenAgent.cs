using Unity.MLAgents;
using Unity.MLAgents.Actuators;
using Unity.MLAgents.Sensors;
using UnityEngine;

/// <summary>
/// Baseline őr: egyetlen ágens, nincs kommunikáció.
/// A tolvajt CSAK a Ray Perception Sensor-on keresztül "látja" (a láthatatlan tolvajt nem).
///
/// Behavior Parameters beállítás:
///   Behavior Name: Warden
///   Vector Observation -> Space Size: 8
///   Actions -> Discrete Branches: 2  (Branch 0 Size = 3, Branch 1 Size = 3)
///
/// Az őr az Arena GYEREKE legyen (az ArenaManager-t a szülők közt keresi).
/// </summary>
[RequireComponent(typeof(Rigidbody))]
public class WardenAgent : Agent
{
    [Header("Mozgás")]
    public float moveSpeed = 5f;
    public float turnSpeed = 180f;      // fok / másodperc

    [Header("Elfogás")]
    public float catchDistance = 1.3f;  // vízszintes távolság, ami alatt elkapta

    [Header("Megfigyelés")]
    public float mapHalfSize = 15f;     // a pálya fél-mérete, normalizáláshoz
    [Tooltip("Tudja-e az őr, hogy a trófeát már felvették (riasztás). Kikapcsolva mindig 0-t kap.")]
    public bool observeTrophyTaken = true;

    [Header("Jutalmak")]
    public float catchReward = 1f;
    public float stolenPenalty = -1f;
    [Tooltip("Az egész epizód alatt összesen ennyi büntetés gyűlik, ha lejár az idő")]
    public float timePenaltyTotal = 0.5f;

    ArenaManager arena;
    Rigidbody rb;

    public override void Initialize()
    {
        rb = GetComponent<Rigidbody>();
        arena = GetComponentInParent<ArenaManager>();

        // Az Arena és az őr együtt jön létre és semmisül meg, ezért nem kell leiratkozni.
        arena.ThiefCaught += OnThiefCaught;
        arena.TrophyStolen += OnTrophyStolen;
        arena.EpisodeTimedOut += OnTimedOut;
    }

    public override void OnEpisodeBegin()
    {
        // Az őr indítja újra a pályát (az Auto Reset Without Agents legyen KIKAPCSOLVA).
        arena.ResetArena();

        var spawn = arena.GetRandomGuardSpawn();
        rb.linearVelocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;

        // A spawn pont a padló szintjén van, a kapszula közepe 1 egységgel fölötte.
        transform.SetPositionAndRotation(
            spawn.position + Vector3.up,
            Quaternion.Euler(0f, Random.Range(0f, 360f), 0f));
    }

    // 8 érték (a Space Size-nak ezzel kell egyeznie)
    public override void CollectObservations(VectorSensor sensor)
    {
        Transform a = arena.transform;

        // Saját pozíció az Arena koordinátáiban (így több Arena példánynál is ugyanaz az érték)
        Vector3 p = a.InverseTransformPoint(transform.position);
        sensor.AddObservation(p.x / mapHalfSize);                   // 1
        sensor.AddObservation(p.z / mapHalfSize);                   // 2

        // Merre néz (Arena koordinátákban)
        Vector3 f = a.InverseTransformDirection(transform.forward);
        sensor.AddObservation(f.x);                                 // 3
        sensor.AddObservation(f.z);                                 // 4

        // Saját sebesség az őr saját koordinátáiban
        Vector3 v = transform.InverseTransformDirection(rb.linearVelocity) / moveSpeed;
        sensor.AddObservation(v.x);                                 // 5
        sensor.AddObservation(v.z);                                 // 6

        // Riasztás: felvették-e a trófeát
        sensor.AddObservation(observeTrophyTaken && arena.thief.HasTrophy ? 1f : 0f);   // 7

        // Eltelt idő az epizódból (0..1)
        sensor.AddObservation(arena.EpisodeTime / arena.maxEpisodeSeconds);             // 8
    }

    public override void OnActionReceived(ActionBuffers actions)
    {
        int move = actions.DiscreteActions[0];   // 0 áll, 1 előre, 2 hátra
        int turn = actions.DiscreteActions[1];   // 0 nincs, 1 balra, 2 jobbra

        float fwd = move == 1 ? 1f : move == 2 ? -0.5f : 0f;   // hátrafelé lassabb
        float rot = turn == 1 ? -1f : turn == 2 ? 1f : 0f;

        transform.Rotate(0f, rot * turnSpeed * Time.fixedDeltaTime, 0f);

        Vector3 vel = transform.forward * (fwd * moveSpeed);
        vel.y = rb.linearVelocity.y;            // a gravitációt meghagyjuk
        rb.linearVelocity = vel;

        // Kis időbüntetés, hogy siessen (az epizód hosszától független összeggel)
        AddReward(-timePenaltyTotal * Time.fixedDeltaTime / arena.maxEpisodeSeconds);

        // Elfogás: akkor is elkapja, ha a tolvaj láthatatlan, de hozzáér
        var thief = arena.thief;
        if (arena.EpisodeRunning && thief.CurrentState != ThiefBot.State.Done)
        {
            Vector3 d = thief.transform.position - transform.position;
            d.y = 0f;
            if (d.magnitude < catchDistance) thief.GetCaught();
        }
    }

    // Kézi vezérlés teszteléshez (Behavior Type: Heuristic Only): W/S = előre/hátra, A/D = fordulás
    public override void Heuristic(in ActionBuffers actionsOut)
    {
        var d = actionsOut.DiscreteActions;
        d[0] = Input.GetKey(KeyCode.W) ? 1 : Input.GetKey(KeyCode.S) ? 2 : 0;
        d[1] = Input.GetKey(KeyCode.A) ? 1 : Input.GetKey(KeyCode.D) ? 2 : 0;
    }

    void OnThiefCaught()
    {
        AddReward(catchReward);
        EndEpisode();
    }

    void OnTrophyStolen()
    {
        AddReward(stolenPenalty);
        EndEpisode();
    }

    void OnTimedOut()
    {
        // Nem "valódi" vég, ezért megszakításként jelezzük a tanulónak
        EpisodeInterrupted();
    }
}
