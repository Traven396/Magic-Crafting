namespace AgeOfEnlightenment.Spellcasting
{
    using DG.Tweening;
    using FoxheadDev.GestureDetection;
    using UnityEngine;

    /// <summary>
    /// Shared spawn / aim helpers used by route-step action handlers.
    /// Existing action implementations live here until they are moved into handler classes.
    /// </summary>
    public static class SpellActionHelpers
    {
        public static GameObject SpawnObject(RouteStepAction action)
        {
            GameObject spawnedObject = Object.Instantiate(action.Prefab);

            spawnedObject.transform.localScale = Vector3.one * action.SpawnSize;

            spawnedObject.layer = action.SpawnLayer;

            return spawnedObject;
        }

        public static Vector3 GetShootDirection(SpellShootDirection shootDirection, Transform castOrigin, PhysicsTracker tracker)
        {
            switch (shootDirection)
            {
                case SpellShootDirection.Left:
                    return -castOrigin.right;

                case SpellShootDirection.Right:
                    return castOrigin.right;

                case SpellShootDirection.Up:
                    return castOrigin.up;

                case SpellShootDirection.Down:
                    return -castOrigin.up;

                case SpellShootDirection.Forward:
                    return castOrigin.forward;

                case SpellShootDirection.Back:
                    return -castOrigin.forward;

                case SpellShootDirection.PlayerDirection:
                    return Camera.main.transform.forward;

                case SpellShootDirection.PlayerDirectionWithCastVelocity:
                    return Vector3.Slerp(tracker.Velocity.normalized, Camera.main.transform.forward, 0.5f);
            }

            return castOrigin.forward;
        }
        public static Vector3 GetSpawnLocation(RouteStepAction action, SpellActionContext context)
        {
            //Depending on what sort of offset we are doing
            Vector3 spawnLocation = Vector3.zero;
            Transform offsetObject = null;
            //Spawn location
            switch (action.SpawnLocation)
            {
                case ObjectSpawnLocation.Cast_Origin:
                    spawnLocation = context.CastOrigin.position;
                    offsetObject = context.CastOrigin;
                    break;
                case ObjectSpawnLocation.Caster:
                    spawnLocation = Camera.main.transform.position;
                    offsetObject = Camera.main.transform;
                    break;
                case ObjectSpawnLocation.Target:
                    //We will implement this when we add RuntimeTarget saving
                    break;
                case ObjectSpawnLocation.Runtime_Object:
                    if(context.TryGetRuntimeObject(action.SecondRuntimeKey, out GameObject targetSpawnObject))
                    {
                        spawnLocation = targetSpawnObject.transform.position;
                        offsetObject = targetSpawnObject.transform;
                    }
                    else
                    {
                        Debug.LogError("There is no runtime object with that key. Geulp");
                    }
                    break;
            }
            //Spawn offset
            switch (action.ObjectSpawnOffset)
            {
                case ObjectSpawnOffset.Front:
                    spawnLocation += offsetObject.forward * action.OffsetAmount;
                    break;
                case ObjectSpawnOffset.Behind:
                    spawnLocation += -offsetObject.forward * action.OffsetAmount;
                    break;
                case ObjectSpawnOffset.Above:
                    spawnLocation += offsetObject.up * action.OffsetAmount;
                    break;
                case ObjectSpawnOffset.Global_Above:
                    spawnLocation += Vector3.up * action.OffsetAmount;
                    break;
                case ObjectSpawnOffset.Below:
                    spawnLocation += -offsetObject.up * action.OffsetAmount;
                    break;
                case ObjectSpawnOffset.Global_Below:
                    spawnLocation += Vector3.down * action.OffsetAmount;
                    break;
                case ObjectSpawnOffset.Left:
                    spawnLocation += -offsetObject.right * action.OffsetAmount;
                    break;
                case ObjectSpawnOffset.Right:
                    spawnLocation += offsetObject.right * action.OffsetAmount;
                    break;
            }
            //Grounded
            if (action.GroundedSpawn)
            {
                if(Physics.Raycast(spawnLocation, Vector3.down, out RaycastHit hit, Mathf.Infinity, action.GroundLayers))
                {
                    spawnLocation = hit.point;
                }
                else
                {
                    Debug.LogError("So we didn't actually hit any sort of ground, so the spawn location did not move down. Whoops");
                }
            }

            return spawnLocation;
        }

        public static void LaunchProjectile(RouteStepAction action, SpellActionContext context)
        {
            if (context.ParentSession == null)
            {
                Debug.LogError("LaunchProjectile can only run after a SpellcastingSession has started.");
                return;
            }

            if (!context.TryGetRuntimeObject(action.RuntimeKey, out GameObject projectileObject))
            {
                Debug.LogError($"No runtime object exists with key {action.RuntimeKey}.");
                return;
            }

            if (!projectileObject.TryGetComponent(out SpellProjectile projectile))
            {
                Debug.LogError($"Runtime object {action.RuntimeKey} has no SpellProjectile.");
                return;
            }

            Vector3 direction = GetShootDirection(action.ShootDirection, context.CastOrigin, context.CasterPhysicsTracker);
            Entity target = null;
            if (action.TargetedProjectile)
            {
                target = SpellTargetManager.GetTarget(action.TargetSettings, context);
            }

            context.ParentSession.LaunchProjectile(projectile, direction, action.ProjectileSpeed, action.ProjectileLifetime, action.ProjectileModifiers, action.ProjectileCallbacks, target);
        }

    }
}
