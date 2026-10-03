namespace MyNamespace
{
    using Alchemy.Inspector;
    using System;
    using UnityEngine;

    [Serializable]
    public abstract class SpellcastingObjectSpawnModifier
    {
        public abstract void ModifyObject(GameObject targetObject);
    }



    [Serializable]
    public class SpawnObjectOnGround : SpellcastingObjectSpawnModifier
    {
        public bool InfiniteDistance;
        [HideIf("InfiniteDistance")] public float MaxDistance;
        public LayerMask IgnoredLayers;
        public override void ModifyObject(GameObject targetObject)
        {
            if (Physics.Raycast(targetObject.transform.position, Vector3.down, out RaycastHit hit, InfiniteDistance ? float.PositiveInfinity : MaxDistance, ~IgnoredLayers))
            {
                targetObject.transform.position = hit.point;
            }
        }
    }

}