namespace AgeOfEnlightenment.Spellcasting
{
    using System;
    using UnityEngine;

    [Serializable]
    public abstract class SpellProjectileBehaviourModifier
    {
        public abstract void Launch(SpellProjectile projectile);
        public abstract void Tick(SpellProjectile projectile, float deltaTime);

        public abstract void LateTick(SpellProjectile projectile, float deltaTime);
    }

    [Serializable]
    public class HomingProjectileModifier : SpellProjectileBehaviourModifier
    {
        [SerializeField] float HomingStrength;

        public override void Launch(SpellProjectile projectile)
        {

        }

        public override void Tick(SpellProjectile projectile, float deltaTime)
        {
            if (projectile.CurrentTarget)
            {
                Vector3 direction = (projectile.CurrentTarget.Rigidbody.worldCenterOfMass - projectile.Rigidbody.position).normalized;

                Quaternion targetRotation = Quaternion.LookRotation(direction);

                Quaternion nextRotation = Quaternion.RotateTowards(projectile.Rigidbody.rotation, targetRotation, HomingStrength * deltaTime);

                projectile.Rigidbody.MoveRotation(nextRotation);
                projectile.Rigidbody.linearVelocity = projectile.transform.forward * projectile.Speed; 
            }
        }
        public override void LateTick(SpellProjectile projectile, float deltaTime)
        {

        }
    }
    [Serializable]
    public class LookTowardsLaunchModifier : SpellProjectileBehaviourModifier
    {
        [SerializeField] bool IgnoreY;
        public override void Launch(SpellProjectile projectile)
        {
            if (IgnoreY)
            {
                Vector3 velocity = projectile.MovementDirection;
                
                velocity.y = 0;

                projectile.transform.forward = velocity.normalized;
            }
            else
                projectile.transform.forward = projectile.MovementDirection;
        }

        public override void Tick(SpellProjectile projectile, float deltaTime)
        {
        }
        public override void LateTick(SpellProjectile projectile, float deltaTime)
        {
        }
    }
    [Serializable]
    public class PlayAudioOnSpawn : SpellProjectileBehaviourModifier
    {
        [SerializeField] AudioClip clip;
        [SerializeField] float volume;
        [SerializeField] float volumeModifier;
        [SerializeField] float pitchModifier;
        public override void Launch(SpellProjectile projectile)
        {
            if (clip)
            {
                SoundManagerSO.PlayClipAtPoint(clip, projectile.transform.position, volume, pitchModifier, volumeModifier);
            }
        }

        public override void Tick(SpellProjectile projectile, float deltaTime)
        {
        }
        public override void LateTick(SpellProjectile projectile, float deltaTime)
        {
        }
    }
    [Serializable]
    public class DebugModifier : SpellProjectileBehaviourModifier
    {
        public override void LateTick(SpellProjectile projectile, float deltaTime)
        {
            Debug.Log("We lately tick");
        }

        public override void Launch(SpellProjectile projectile)
        {
            Debug.Log("We just launched. Woo");
        }

        public override void Tick(SpellProjectile projectile, float deltaTime)
        {
            Debug.Log("We are ticking");
        }
    }
    [Serializable]
    public class StickToGroundModifier : SpellProjectileBehaviourModifier
    {
        [SerializeField] Vector3 RaycastOffset;
        public override void Launch(SpellProjectile projectile)
        {
        }
        public override void Tick(SpellProjectile projectile, float deltaTime)
        {
            if (Physics.Raycast((projectile.transform.position + RaycastOffset), Vector3.down, out RaycastHit hit, Mathf.Infinity))
            {
                projectile.transform.position = new Vector3(projectile.transform.position.x, hit.point.y, projectile.transform.position.z);
            }
        }
        public override void LateTick(SpellProjectile projectile, float deltaTime)
        {
        }
    }
}