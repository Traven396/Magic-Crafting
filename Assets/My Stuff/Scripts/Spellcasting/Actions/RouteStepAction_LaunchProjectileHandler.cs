namespace AgeOfEnlightenment.Spellcasting
{
	using UnityEngine;
    using static AgeOfEnlightenment.Spellcasting.SpellTargetManager;

    public class RouteStepAction_LaunchProjectileHandler : IRouteStepActionHandler
    {
        public RouteStepActionType Type => RouteStepActionType.LaunchProjectileBurst;

        public void Execute(RouteStepAction action, SpellActionContext context)
        {
            if (context.ParentSession == null)
            {
                Debug.LogError("LaunchProjectile can only run after a SpellcastingSession has started.");
                return;
            }

            SpellTarget target = new SpellTarget();

            if (action.TargetedProjectile)
            {
                if(context.TryGetRuntimeTarget(action.RuntimeKey, out SpellTarget[] targets))
                {
                    if (targets.Length > 0)
                        target = targets[0];
                }
            }

            for (int i = 0; i < action.ProjectileCount; i++)
            {
                var projectile = SpellActionHelpers.SpawnObject(action).GetComponent<SpellProjectile>();

                projectile.transform.position = SpellActionHelpers.GetSpawnLocation(action, context);

                if (!projectile)
                {
                    Debug.LogError("Spawned projectile does not have SpellProjectile attached.");
                    return;
                }

                Vector3 spread = new(Random.Range(-action.BurstSpread, action.BurstSpread), Random.Range(-action.BurstSpread, action.BurstSpread), Random.Range(-action.BurstSpread, action.BurstSpread));

                Vector3 direction = SpellActionHelpers.GetShootDirection(action.ShootDirection, context.CastOrigin, context.CasterPhysicsTracker);

                direction += context.CastOrigin.TransformDirection(spread);

                context.ParentSession.LaunchProjectile(projectile, direction, action.ProjectileSpeed, action.ProjectileLifetime, action.ProjectileModifiers, action.ProjectileCallbacks, target);
            }
        }
    }

}