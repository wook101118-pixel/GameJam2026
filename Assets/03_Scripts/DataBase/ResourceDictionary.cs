using System;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "ResourceDictionary", menuName = "DataBase/ResourceDictionary")]
public sealed class ResourceDictionary : ScriptableObject
{
    [SerializeField] private ResourceSO[] resources = Array.Empty<ResourceSO>();
    private Dictionary<ResourceType, ResourceSO> lookup;

    public ResourceSO this[ResourceType type]
    {
        get
        {
            if (lookup == null)
            {
                var entries = new Dictionary<ResourceType, ResourceSO>();
                foreach (var resource in resources)
                {
                    if (!resource || !entries.TryAdd(resource.ResourceType, resource))
                        throw new InvalidOperationException("Missing or duplicate resource in " + name);
                }
                lookup = entries;
            }
            return lookup[type];
        }
    }

    private void OnValidate() => lookup = null;
}
