using Unity.MLAgents;
using Unity.MLAgents.Actuators;
using Unity.MLAgents.Sensors;
using UnityEngine;


[RequireComponent(typeof(Rigidbody))]
public class WardenAgent : Agent
{
    [Header("Mozgás")]
    public float moveSpeed = 5f;
    public float turnSpeed = 180f;      

    [Header("Elfogás")]
    public float catchDistance = 1.3f;  

    [Header("Megfigyelés")]
    public float mapHalfSize = 15f;     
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

        
        arena.ThiefCaught += OnThiefCaught;
        arena.TrophyStolen += OnTrophyStolen;
        arena.EpisodeTimedOut += OnTimedOut;
    }

    public override void OnEpisodeBegin()
    {
        
        arena.ResetArena();

        var spawn = arena.GetRandomGuardSpawn();
        rb.linearVelocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;

        
        transform.SetPositionAndRotation(
            spawn.position + Vector3.up,
            Quaternion.Euler(0f, Random.Range(0f, 360f), 0f));
    }

    
    public override void CollectObservations(VectorSensor sensor)
    {
        Transform a = arena.transform;

        
        Vector3 p = a.InverseTransformPoint(transform.position);
        sensor.AddObservation(p.x / mapHalfSize);                  
        sensor.AddObservation(p.z / mapHalfSize);                   

       
        Vector3 f = a.InverseTransformDirection(transform.forward);
        sensor.AddObservation(f.x);                                 
        sensor.AddObservation(f.z);                                 

        
        Vector3 v = transform.InverseTransformDirection(rb.linearVelocity) / moveSpeed;
        sensor.AddObservation(v.x);                                 
        sensor.AddObservation(v.z);                                 

        
        sensor.AddObservation(observeTrophyTaken && arena.thief.HasTrophy ? 1f : 0f);   

        
        sensor.AddObservation(arena.EpisodeTime / arena.maxEpisodeSeconds);             
    }

    public override void OnActionReceived(ActionBuffers actions)
    {
        int move = actions.DiscreteActions[0];   
        int turn = actions.DiscreteActions[1];   

        float fwd = move == 1 ? 1f : move == 2 ? -0.5f : 0f;   
        float rot = turn == 1 ? -1f : turn == 2 ? 1f : 0f;

        transform.Rotate(0f, rot * turnSpeed * Time.fixedDeltaTime, 0f);

        Vector3 vel = transform.forward * (fwd * moveSpeed);
        vel.y = rb.linearVelocity.y;            // a gravitációt meghagyjuk
        rb.linearVelocity = vel;

        // Kis időbüntetés, hogy siessen (az epizód hosszától független összeggel)
        AddReward(-timePenaltyTotal * Time.fixedDeltaTime / arena.maxEpisodeSeconds);

       
        var thief = arena.thief;
        if (arena.EpisodeRunning && thief.CurrentState != ThiefBot.State.Done)
        {
            Vector3 d = thief.transform.position - transform.position;
            d.y = 0f;
            if (d.magnitude < catchDistance) thief.GetCaught();
        }
    }

    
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
        
        EpisodeInterrupted();
    }
}
