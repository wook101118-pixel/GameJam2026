using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

// One trail per selected group. Use the agent's actual path, including the
// reachable part of a partial path, and never draw a straight shortcut.
public sealed class PheromoneView : MonoBehaviour
{
    private readonly List<SpriteRenderer> arrows = new();
    private readonly Vector3[] corners = new Vector3[128];
    private AntGroup group;
    private UndergroundLighting settings;
    private ParticleSystem smoke;
    private SpriteRenderer icon;
    private Camera view;
    private Color color;
    private float nextSmoke;
    private float nextPath;

    public void Initialize(AntGroup owner, UndergroundLighting lighting, Color tint)
    {
        group = owner;
        settings = lighting;
        view = Camera.main;
        color = tint;
        icon = WorldIndicators.Create(transform, WorldIndicators.Pin, color, 2.2f);
        var layers = SortingLayer.layers;
        icon.sortingLayerID = layers[layers.Length - 1].id;
        icon.sortingOrder = short.MaxValue;
        smoke = lighting.CreateEmitter("Pheromone", transform);
    }

    public void Clear()
    {
        HideArrows(0);
        smoke.Clear();
        nextPath = 0;
    }

    private void LateUpdate()
    {
        if (!settings || !view) return;
        icon.enabled = settings.PheromoneIcons;
        icon.transform.localPosition = Vector3.up * 2.8f;
        icon.transform.rotation = view.transform.rotation;
        Vector3 screen = view.WorldToScreenPoint(icon.transform.position);
        icon.enabled &= screen.z > view.nearClipPlane;
        screen.z = view.nearClipPlane + 0.1f;
        icon.transform.position = view.ScreenToWorldPoint(screen);
        icon.transform.localScale = Vector3.one * Mathf.Clamp(view.orthographicSize * 0.12f, 1.6f, 4f);
        if (!settings.PheromoneSmoke || view.orthographicSize > 30f)
        {
            if (smoke.particleCount != 0) smoke.Clear();
        }
        else if (Time.time >= nextSmoke)
        {
            nextSmoke = Time.time + 0.14f;
            var particle = new ParticleSystem.EmitParams
            {
                position = transform.position + Vector3.up,
                velocity = new Vector3(0.3f, 1.6f, 0.1f),
                startLifetime = 0.9f,
                startColor = new Color(color.r, color.g, color.b, 0.35f),
                startSize = 1.5f
            };
            smoke.Emit(particle, 1);
        }

        NavMeshAgent leader = null;
        if (settings.TrailArrows)
        {
            foreach (var member in group.Members)
            {
                if (!member || !member.IsSelected) continue;
                var agent = member.GetComponent<NavMeshAgent>();
                if (!agent.isActiveAndEnabled || !agent.isOnNavMesh || agent.pathPending ||
                    !agent.hasPath || agent.isPathStale) continue;
                leader = agent;
                break;
            }
        }
        if (!leader)
        {
            HideArrows(0);
            nextPath = 0;
            return;
        }
        if (Time.time < nextPath) return;
        nextPath = Time.time + 0.2f;
        DrawTrail(leader.path.GetCornersNonAlloc(corners));
    }

    private void DrawTrail(int count)
    {
        int used = 0;
        float spacing = Mathf.Clamp(view.orthographicSize * 0.12f, 1.8f, 4f);
        float next = spacing * 0.5f;
        for (int i = 1; i < count; i++)
        {
            Vector3 segment = corners[i] - corners[i - 1];
            if (SurfaceWorld.IsAbove(corners[i]) != SurfaceWorld.IsAbove(corners[i - 1]))
            {
                next = spacing * 0.5f;
                continue;
            }
            float length = segment.magnitude;
            if (length < 0.001f) continue;
            Vector3 direction = segment / length;
            while (next < length)
            {
                if (arrows.Count == used)
                    arrows.Add(WorldIndicators.Create(transform, WorldIndicators.Arrow, color, 1f));
                var arrow = arrows[used++];
                arrow.enabled = true;
                arrow.transform.position = corners[i - 1] + direction * next + Vector3.up * 0.55f;
                arrow.transform.rotation = Quaternion.LookRotation(Vector3.down, direction);
                arrow.transform.localScale = Vector3.one * (spacing * 0.55f);
                next += spacing;
            }
            next -= length;
        }
        HideArrows(used);
    }

    private void HideArrows(int first)
    {
        for (int i = first; i < arrows.Count; i++) arrows[i].enabled = false;
    }
}
