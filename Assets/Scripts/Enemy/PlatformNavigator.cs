using System.Collections.Generic;
using UnityEngine;

public class PlatformEdge
{
    public PlatformNode from, to;
    public float launchX; // where to stand before jumping (jump links)
    public float landX; // where to aim on 'to'
    public bool needsJump; // false = walk off the edge and fall
    public int side; // direction of travel when walking off
    public float cost;
    public float blockedUntil; // set when the link failed
    public float launchMin, launchMax;
    public bool vertical;
    public float requiredJumpVelocity;
    public float landMin, landMax; // landing range on 'to'
    public float drift; // vertical jumps: horizontal distance covered while rising
}

public class PlatformNavigator
{
    private enum Phase { Approach, Airborne }

    private const float ArriveTolerance = 0.15f;
    private const float MaxAirTime = 3f;
    private const float BlockDuration = 8f;
    private const float ApexClearance = 0.1f;
    private const float MinHeightDifference = 0.1f;
    private string lastPlanLog;
    private readonly EnemyController enemy;

    // Jump model, read from the enemy's real physics settings
    private float gravity, damping, dt, effSpeed;

    private List<PlatformEdge>[] adjacency;
    private int edgeCount;
    private bool warnedNoGraph;

    private PlatformNode lastPlayerNode, goalNode;
    private List<PlatformEdge> path;
    private int edgeIndex;
    private Phase phase;
    private float airbornSince;
    private const float JumpMargin = 0.5f;
    private const float JumpDrift = 1.2f;   // vertical jumps travel this far sideways instead of going straight up

    public PlatformNavigator(EnemyController controller)
    {
        enemy = controller;
    }

    public bool IsAirborne => path != null && phase == Phase.Airborne;

    public void Reset()
    {
        path = null;
        edgeIndex = 0;
        goalNode = null;
        phase = Phase.Approach;
    }

    // Returns true if it took control of the movement this frame,
    // false if the normal chase should run (same platform, or no way to get there).
    public bool Step()
    {
        var graph = PlatformGraph.Instance;
        if (graph == null)
        {
            if (!warnedNoGraph)
            {
                Debug.LogWarning("PlatformNavigator : no PlatformGraph in the scene. Platform navigation is off.", enemy);
                warnedNoGraph = true;
            }
            return false;
        }
        if (adjacency == null) BuildAdjacency(graph);

        bool grounded = enemy.IsGrounded();
        PlatformNode me = grounded ? graph.NodeOf(enemy.GroundCollider()) : null;

        // Walking off an edge: the ground disappearing is the plan, not a failure
        if (!grounded && phase == Phase.Approach && path != null
            && edgeIndex < path.Count && !path[edgeIndex].needsJump)
            BeginAirborne();

        if (phase == Phase.Airborne && path != null)
            return StepAirborne(me, grounded);

        PlatformNode target = TrackPlayerPlatform(graph);
        if (target == null || !grounded || me == null || me == target)
        {
            Reset();
            return false;
        }

        if (path == null || goalNode != target || edgeIndex >= path.Count || path[edgeIndex].from != me)
        {
            path = FindPath(me, target);
            string plan = path == null
            ? "NONE"
            : string.Join(" ", path.ConvertAll(e => $"#{e.from.index}->#{e.to.index}"));
            string blocked = "";
            foreach (var list in adjacency)
                foreach (var e in list)
                    if (Time.time < e.blockedUntil)
                        blocked += $" #{e.from.index}->#{e.to.index}({e.blockedUntil - Time.time:0}s)";

            string msg = $"[Nav] plan : me #{me.index}(y={me.topY:0.0}) -> target #{target.index}(y={target.topY:0.0}) = {plan} | blocks:{(blocked == "" ? " none" : blocked)}";
            if (msg != lastPlanLog) { lastPlanLog = msg; Debug.Log(msg, enemy); }
            goalNode = target;
            edgeIndex = 0;
            phase = Phase.Approach;
            if (path == null) return false;
        }

        return StepApproach();
    }

    private float MinJumpVelocity(float deltaY, float neededDistance, float maxV, float clearDistance = 0f)
    {
        float safety = enemy.Config.jumpReachSafety;

        bool Ok(float v)
        {
            if (JumpPhysics.ApexHeight(v, gravity, damping, dt) < deltaY + JumpMargin) return false;
            if (clearDistance > 0f)
            {
                // Jumping off an edge: the body must be past it before coming back down
                float tc = JumpPhysics.TimeToDescendThrough(v, 0f, gravity, damping, dt);
                if (tc < 0f || effSpeed * tc * safety < clearDistance) return false;
            }
            float t = JumpPhysics.TimeToDescendThrough(v, deltaY, gravity, damping, dt);
            return t >= 0f && effSpeed * t * safety >= neededDistance;
        }

        if (!Ok(maxV)) return maxV;

        float lo = 0f, hi = maxV;
        for (int i = 0; i < 14; i++)
        {
            float mid = (lo + hi) * 0.5f;
            if (Ok(mid)) hi = mid; else lo = mid;
        }
        return hi;
    }

    // ---------- Execution ----------
    private bool StepApproach()
    {
        var edge = path[edgeIndex];
        float speed = enemy.Config.moveSpeed;

        if (!edge.needsJump)
        {
            // Walk off the edge; the fall starts by itself
            enemy.MoveHorizontal(edge.side * speed);
            if (!enemy.IsGrounded()) BeginAirborne();
            return true;
        }

        float takeoffX = Mathf.Clamp(enemy.CenterX, edge.launchMin, edge.launchMax);
        float dx = takeoffX - enemy.CenterX;
        if (Mathf.Abs(dx) > ArriveTolerance)
        {
            enemy.MoveHorizontal(Mathf.Sign(dx) * speed);
            return true;
        }

        if (enemy.CanJump())
        {
            // No stop before the jump: the run-up carries into the air
            if (edge.vertical) edge.landX = DriftLanding(edge, takeoffX);
            enemy.Jump(edge.requiredJumpVelocity);
            BeginAirborne();
        }
        else enemy.StopHorizontal();
        return true;
    }

    // Vertical jumps drift toward the player instead of going straight up
    private float DriftLanding(PlatformEdge edge, float takeoffX)
    {
        float toPlayer = enemy.Player.position.x - takeoffX;
        float dir = Mathf.Abs(toPlayer) > 0.1f
            ? Mathf.Sign(toPlayer)
            : ((edge.to.minX + edge.to.maxX) * 0.5f >= takeoffX ? 1f : -1f);
        return Mathf.Clamp(takeoffX + dir * edge.drift, edge.landMin, edge.landMax);
    }

    private void BeginAirborne()
    {
        phase = Phase.Airborne;
        airbornSince = Time.time;
    }

    private bool StepAirborne(PlatformNode me, bool grounded)
    {
        var edge = path[edgeIndex];

        bool landed = grounded && Time.time > airbornSince + 0.1f && enemy.Rb.linearVelocity.y <= 0.1f;
        if (landed && !edge.needsJump && me == edge.from) landed = false;
        
        if (landed)
        {
            enemy.StopHorizontal();
            if (me == edge.to)
            {
                edgeIndex++;
                phase = Phase.Approach;
                if (path.Count <= edgeIndex) Reset();
            }
            else
            {
                // Landed somewhere else than planned: avoid this link for a while
                Debug.Log($"[Nav] link #{edge.from.index}->#{edge.to.index} failed: landed on #{(me != null ? me.index.ToString() : "?")}", enemy);
                edge.blockedUntil = Time.time + BlockDuration;
                Reset();
            }
            return true;
        }

        if (Time.time - airbornSince > MaxAirTime)
        {
            Debug.Log($"[Nav] link #{edge.from.index}->#{edge.to.index} failed: still airborne after {MaxAirTime}s", enemy);
            edge.blockedUntil = Time.time + BlockDuration;
            Reset();
            return false;
        }

        // Steer toward the landing point
        float dx = edge.landX - enemy.CenterX;
        if (Mathf.Abs(dx) > 0.05f) enemy.MoveHorizontal(Mathf.Sign(dx) * enemy.Config.moveSpeed);
        else enemy.StopHorizontal();
        return true;
    }

    // The platform under the player. Only updated while the player is grounded,
    // so a jump doesn't make the enemy change plans.
    private PlatformNode TrackPlayerPlatform(PlatformGraph graph)
    {
        var movement = enemy.PlayerMovement;
        bool playerGrounded = movement == null || movement.IsGrounded;

        if (playerGrounded || lastPlayerNode == null)
        {
            Vector2 origin = enemy.PlayerCollider != null 
                ? (Vector2)enemy.PlayerCollider.bounds.center
                : (Vector2)enemy.Player.position;

            PlatformNode node = graph.NodeBelow(origin);
            if (node != null) lastPlayerNode = node;
        }
        return lastPlayerNode;
    }

    // ---------- Path choice: a weighted walk toward the goal, one edge at a time ----------
    // Every platform knows its cheapest cost to the goal. At each step the enemy picks among
    // all outgoing links, a link being likelier the less it detours from the best one.
    // No enumeration cap, so every starting link stays in the draw.
    private const int MaxPathEdges = 5;
    private const int SampleAttempts = 6;
    private const float PathTemperature = 2.5f;   // higher = more random choices
    private const float MaxDetour = 6f;           // a link costing more than the best one + this is never taken
    private const float WalkCostPerUnit = 0.3f;
    private const float BlockPenalty = 10f;       // a link that recently failed is avoided if another route exists, retried otherwise

    private float[] costToGoal;

    private float LinkCost(PlatformEdge e) => e.cost + (Time.time < e.blockedUntil ? BlockPenalty : 0f);

    private List<PlatformEdge> FindPath(PlatformNode from, PlatformNode to)
    {
        ComputeCostToGoal(to);
        if (float.IsInfinity(costToGoal[from.index])) return null;

        for (int attempt = 0; attempt < SampleAttempts; attempt++)
        {
            var route = SampleRoute(from, to);
            if (route != null) return route;
        }
        return ShortestRoute(from, to);
    }

    // Cheapest cost from every platform to the goal (blocked links ignored)
    private void ComputeCostToGoal(PlatformNode goal)
    {
        if (costToGoal == null || costToGoal.Length != adjacency.Length)
            costToGoal = new float[adjacency.Length];

        for (int i = 0; i < costToGoal.Length; i++) costToGoal[i] = float.PositiveInfinity;
        costToGoal[goal.index] = 0f;

        bool changed = true;
        for (int pass = 0; changed && pass < adjacency.Length; pass++)
        {
            changed = false;
            foreach (var list in adjacency)
            {
                foreach (var e in list)
                {
                    float c = LinkCost(e) + costToGoal[e.to.index];
                    if (c < costToGoal[e.from.index])
                    {
                        costToGoal[e.from.index] = c;
                        changed = true;
                    }
                }
            }
        }
    }

    private List<PlatformEdge> SampleRoute(PlatformNode from, PlatformNode goal)
    {
        var route = new List<PlatformEdge>();
        var visited = new bool[adjacency.Length];
        visited[from.index] = true;

        var at = from;
        float arrivalX = enemy.CenterX;

        while (at != goal)
        {
            if (route.Count >= MaxPathEdges) return null;

            var edge = PickEdge(at, arrivalX, visited);
            if (edge == null) return null;   // dead end: the caller retries

            route.Add(edge);
            arrivalX = edge.vertical ? Mathf.Clamp(arrivalX, edge.launchMin, edge.launchMax) : edge.landX;
            visited[edge.to.index] = true;
            at = edge.to;
        }
        return route;
    }

    private PlatformEdge PickEdge(PlatformNode at, float arrivalX, bool[] visited)
    {
        var options = new List<PlatformEdge>();
        var totals = new List<float>();
        float best = float.PositiveInfinity;

        foreach (var e in adjacency[at.index])
        {
            if (visited[e.to.index]) continue;
            if (float.IsInfinity(costToGoal[e.to.index])) continue;

            float takeoffX = Mathf.Clamp(arrivalX, e.launchMin, e.launchMax);
            float total = LinkCost(e) + Mathf.Abs(takeoffX - arrivalX) * WalkCostPerUnit + costToGoal[e.to.index];
            options.Add(e);
            totals.Add(total);
            if (total < best) best = total;
        }
        if (options.Count == 0) return null;

        float sum = 0f;
        var weights = new float[options.Count];
        for (int i = 0; i < options.Count; i++)
        {
            float extra = totals[i] - best;
            weights[i] = extra > MaxDetour ? 0f : Mathf.Exp(-extra / PathTemperature);
            sum += weights[i];
        }

        float roll = Random.value * sum;
        for (int i = 0; i < options.Count; i++)
        {
            roll -= weights[i];
            if (weights[i] > 0f && roll <= 0f) return options[i];
        }
        return options[totals.IndexOf(best)];
    }

    // Fallback: always the cheapest link, which can't loop since costs are positive
    private List<PlatformEdge> ShortestRoute(PlatformNode from, PlatformNode goal)
    {
        var route = new List<PlatformEdge>();
        var at = from;

        while (at != goal && route.Count < adjacency.Length)
        {
            PlatformEdge pick = null;
            float pickCost = float.PositiveInfinity;
            foreach (var e in adjacency[at.index])
            {
                float c = LinkCost(e) + costToGoal[e.to.index];
                if (c < pickCost) { pickCost = c; pick = e; }
            }
            if (pick == null) return null;
            route.Add(pick);
            at = pick.to;
        }
        return at == goal ? route : null;
    }

    // ---------- Building the links ----------

    private void BuildAdjacency(PlatformGraph graph)
    {
        var nodes = graph.Nodes;
        var cfg = enemy.Config;

        gravity = Mathf.Abs(Physics2D.gravity.y) * enemy.Rb.gravityScale;
        damping = enemy.Rb.linearDamping;
        dt = Time.fixedDeltaTime;
        // Horizontal speed is re-applied every frame, then damped once per physics step
        effSpeed = cfg.moveSpeed / (1f + dt * damping);

        adjacency = new List<PlatformEdge>[nodes.Count];
        for (int i = 0; i < nodes.Count; i++) adjacency[i] = new List<PlatformEdge>();
        edgeCount = 0;

        foreach (var a in nodes)
        {
            foreach (var b in nodes)
            {
                if (a == b) continue;
                float deltaY = b.topY - a.topY;
                if (deltaY < -MinHeightDifference) AddDropEdges(a,b ,deltaY);
                else AddJumpEdge(a, b, deltaY);
            }
        }

        float apex = JumpPhysics.ApexHeight(cfg.jumpVelocity, gravity, damping, dt);
        Debug.Log($"[PlatformNavigator] {enemy.name}: jump apex {apex:0.00} units, " +
                  $"{edgeCount} links between {nodes.Count} platforms", enemy);
    }

    private void Add(PlatformEdge e)
    {
        if (e.to.topY < e.from.topY - MinHeightDifference)
            Debug.Log($"[Nav] #{e.from.index}->#{e.to.index} drop: {(e.needsJump ? $"JUMP-OFF v={e.requiredJumpVelocity:0.0}" : "WALK-OFF")}");
        var list = adjacency[e.from.index];
        for (int i = 0; i < list.Count; i++)
        {
            if (list[i].to == e.to && list[i].side == e.side) 
            {
                if (e.cost < list[i].cost) list[i] = e;
                return;
            }
        }
        list.Add(e);
        edgeCount++;
    }

    // B is higher than A, or at about the same height: a jump
    private void AddJumpEdge(PlatformNode a, PlatformNode b, float deltaY)
    {
        var cfg = enemy.Config;
        bool higher = deltaY > MinHeightDifference;
        string tag = $"[Nav] #{a.index}->#{b.index} (dY {deltaY:0.00})";

        if (higher && !b.oneWay) { Debug.Log($"{tag} REJET: cible pas oneWay"); return; }

        float aMin = a.minX + cfg.launchInset, aMax = a.maxX - cfg.launchInset;
        float bMin = b.minX + cfg.landingMargin, bMax = b.maxX - cfg.landingMargin;
        if (aMin > aMax || bMin > bMax) { Debug.Log($"{tag} REJET: plateforme trop etroite"); return; }

        bool overlap = aMax >= bMin && bMax >= aMin;
        if (overlap && !higher) return;

        float launchX, landX, launchMin, launchMax;
        if (overlap)
        {
            float lo = Mathf.Max(aMin, bMin), hi = Mathf.Min(aMax, bMax);
            launchMin = lo; launchMax = hi;
            launchX = landX = (lo + hi) * 0.5f;
        }
        else if (bMin > aMax) { launchX = launchMin = launchMax = aMax; landX = bMin; }
        else { launchX = launchMin = launchMax = aMin; landX = bMax; }

        float needed = overlap ? 0f : Mathf.Abs(landX - launchX);

        float apex = JumpPhysics.ApexHeight(cfg.jumpVelocity, gravity, damping, dt);
        if (apex < deltaY + ApexClearance) { Debug.Log($"{tag} REJET: apex {apex:0.00} trop bas"); return; }

        float t = JumpPhysics.TimeToDescendThrough(cfg.jumpVelocity, deltaY, gravity, damping, dt);
        if (t < 0f) { Debug.Log($"{tag} REJET: t<0 (n'atteint pas la hauteur)"); return; }

        float reach = effSpeed * t * cfg.jumpReachSafety;
        if (overlap) needed = Mathf.Min(JumpDrift, reach);   // run-up jump: drift forward while rising
        if (reach < needed) { Debug.Log($"{tag} REJET: portee {reach:0.00} < distance {needed:0.00}"); return; }

        float jumpV = MinJumpVelocity(deltaY, needed, cfg.jumpVelocity);
        if (overlap) landX = Mathf.Clamp(launchX + needed, bMin, bMax);   // gizmo only, recomputed at takeoff

        Debug.Log($"{tag} OK");
        Add(new PlatformEdge
        {
            from = a, to = b, launchX = launchX, landX = landX, needsJump = true,
            launchMin = launchMin, launchMax = launchMax, vertical = overlap,
            landMin = bMin, landMax = bMax, drift = overlap ? needed : 0f,
            cost = 2f + needed * 0.1f,
            requiredJumpVelocity = jumpV
        });
    }

    // B is lower than A: walk off an edge, or jump off it if the gap is too wide for a fall
    private void AddDropEdges(PlatformNode a, PlatformNode b, float deltaY)
    {
        var cfg = enemy.Config;
        float clearance = enemy.HalfWidth + 0.1f;

        for (int side = -1; side <= 1; side += 2)
        {
            // u = side * x, so moving "forward" past the edge always increases u
            float edgeX = side > 0 ? a.maxX : a.minX;
            float uOut = side * edgeX + clearance; // the enemy has fully left A
            float uWalk = uOut + 0.15f; // where it walks to
            float uBmin = side > 0 ? b.minX + cfg.landingMargin : -(b.maxX - cfg.landingMargin);
            float uBmax = side > 0 ? b.maxX - cfg.landingMargin : -(b.minX + cfg.landingMargin);
            if (uBmin > uBmax) continue;

            float uLand = Mathf.Max(uWalk, uBmin);
            if (uLand > uBmax) continue; // nothing of B lies beyond this edge
            
            // 1) Walk off and fall
            float tFall = JumpPhysics.TimeToDescendThrough(0f, deltaY, gravity, damping, dt);
            if (tFall > 0f && effSpeed * tFall * cfg.jumpReachSafety >= uLand - uOut)
            {
                Add(new PlatformEdge
                {
                    // walk-off edge: add
                    launchMin = side * uWalk, launchMax = side * uWalk,
                    from = a, to = b, side = side, needsJump = false,
                    launchX = side * uWalk, landX = side * uLand,
                    cost = 1f + (uLand - uOut) * 0.1f 
                });
                continue;
            }

            // 2) Jump off the edge to go farther
            float uLaunch = side * edgeX - cfg.launchInset;
            float tClear = JumpPhysics.TimeToDescendThrough(cfg.jumpVelocity, 0f, gravity, damping, dt);
            float tLand = JumpPhysics.TimeToDescendThrough(cfg.jumpVelocity, deltaY, gravity, damping, dt);
            if (tClear < 0f || tLand < 0f) continue;

            float s = effSpeed * cfg.jumpReachSafety;
            if (s * tClear < uOut - uLaunch) continue;   // wouldn't clear A's edge before coming down
            if (s * tLand < uLand - uLaunch) continue;

            Add(new PlatformEdge
            {
                // jump-off edge: add
                launchMin = side * uLaunch, launchMax = side * uLaunch,
                from = a, to = b, side = side, needsJump = true,
                launchX = side * uLaunch, landX = side * uLand,
                cost = 2f + (uLand - uLaunch) * 0.1f,
                requiredJumpVelocity = MinJumpVelocity(deltaY, uLand - uLaunch, cfg.jumpVelocity, uOut - uLaunch),
            });
        } 
    }

      // ---------- Debug ----------

    public string Describe()
    {
        if (adjacency == null) return "NAV: pas encore construit";

        var graph = PlatformGraph.Instance;
        PlatformNode me = enemy.IsGrounded() ? graph.NodeOf(enemy.GroundCollider()) : null;

        string s = $"NAV: {edgeCount} liens | moi sur #{(me != null ? me.index.ToString() : "?")}";
        s += $" | joueur sur #{(lastPlayerNode != null ? lastPlayerNode.index.ToString() : "?")}";
        s += $" | phase {phase}";

        if (path == null) s += " | pas de chemin";
        else s += $" | chemin {edgeIndex}/{path.Count}";

        return s;
    }

    public void DrawGizmos()
    {
        if (adjacency == null) return;
        foreach (var list in adjacency)
        {
            foreach (var e in list)
            {
                bool onPath = path != null && path.Contains(e);
                Gizmos.color = onPath ? Color.white
                    : e.needsJump ? new Color(1f, 0.9f, 0.2f, 0.6f)
                    : new Color(0.3f, 1f, 0.3f, 0.6f);

                var p0 = new Vector3(e.launchX, e.from.topY, 0f);
                var p1 = new Vector3(e.landX, e.to.topY, 0f);
                Gizmos.DrawLine(p0, p1);
                Gizmos.DrawWireSphere(p0, 0.08f);
            }
        }
    }
}