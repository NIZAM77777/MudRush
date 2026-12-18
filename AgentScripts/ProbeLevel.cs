using System.Text;
using UnityEngine;
using MudRider.Level;
using MudRider.Terrain;

// Diagnostic: dumps obstacles in the live Gameplay scene with their height above the ground
// and whether they are hazards, plus the terrain height under each. Run via:
//   unity command script run --file AgentScripts/ProbeLevel.cs --entry ProbeLevel.Dump
public static class ProbeLevel
{
    public static string Dump()
    {
        var lm = Object.FindFirstObjectByType<LevelManager>();
        if (lm == null) return "NO LEVEL MANAGER";
        var sb = new StringBuilder();
        int groundMask = 1 << LayerMask.NameToLayer("Ground");
        foreach (var ob in Object.FindObjectsByType<Obstacle>(FindObjectsSortMode.None))
        {
            var col = ob.GetComponentInChildren<Collider2D>();
            float x = ob.transform.position.x;
            // Ground height directly below the obstacle.
            var hit = Physics2D.Raycast(new Vector2(x, 50f), Vector2.down, 100f, groundMask);
            float groundY = hit.collider != null ? hit.point.y : 0f;
            if (col == null) { sb.Append($"{ob.name}@{x:F1} NOCOL haz={ob.IsHazard}; "); continue; }
            float top = col.bounds.max.y;
            float bottom = col.bounds.min.y;
            float width = col.bounds.size.x;
            sb.Append($"{ob.name}@{x:F1} h={(top - groundY):F2} (btm={bottom - groundY:F2}) w={width:F2} haz={ob.IsHazard} trig={col.isTrigger}; ");
        }
        return sb.ToString();
    }
}
