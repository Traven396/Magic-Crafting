namespace AgeOfEnlightenment.Spellcasting
{
    using Alchemy.Inspector;
    using System;
    using UnityEngine;

	[Serializable]
	public abstract class SpellProjectileCallbackAction
	{
        [Flags] public enum ProjectileCallbackType { Impact = 1, Expire = 2, TriggerEnter = 4, TriggerStay = 8, TriggerExit = 16}

        [SerializeField] public ProjectileCallbackType _callbackType;

        public abstract void ProjectileCollide(SpellProjectile projectile, Collision collision);

        public abstract void ProjectileExpire(SpellProjectile projectile);

        public abstract void ProjectileTriggerEnter(SpellProjectile projectile, Collider other);
        public abstract void ProjectileTriggerStay(SpellProjectile projectile, Collider other);
        public abstract void ProjectileTriggerExit(SpellProjectile projectile, Collider other);
    }

    [Serializable]
    public class SpellProjectile_SpawnObject : SpellProjectileCallbackAction
    {
        [SerializeField] [AssetsOnly] GameObject Prefab;
        [SerializeField] float Size = 1;
        [ShowIf("impactType")][SerializeField] bool AlignToNormal;
        public override void ProjectileCollide(SpellProjectile projectile, Collision collision)
        {
            var spawned = GameObject.Instantiate(Prefab, collision.GetContact(0).point, Quaternion.identity);

            spawned.transform.localScale = Vector3.one * Size;

            if (AlignToNormal)
                spawned.transform.forward = collision.GetContact(0).normal;
        }

        public override void ProjectileExpire(SpellProjectile projectile)
        {
            var spawned = GameObject.Instantiate(Prefab, projectile.transform.position, Quaternion.identity);

            spawned.transform.localScale = Vector3.one * Size;
        }

        public override void ProjectileTriggerEnter(SpellProjectile projectile, Collider other)
        {
            var spawned = GameObject.Instantiate(Prefab, projectile.transform.position, Quaternion.identity);

            spawned.transform.localScale = Vector3.one * Size;
        }

        public override void ProjectileTriggerStay(SpellProjectile projectile, Collider other)
        {
            var spawned = GameObject.Instantiate(Prefab, projectile.transform.position, Quaternion.identity);

            spawned.transform.localScale = Vector3.one * Size;
        }

        public override void ProjectileTriggerExit(SpellProjectile projectile, Collider other)
        {
            var spawned = GameObject.Instantiate(Prefab, projectile.transform.position, Quaternion.identity);

            spawned.transform.localScale = Vector3.one * Size;
        }
    }

    [Serializable]
    public class SpellProjectile_PlayAudio : SpellProjectileCallbackAction
    {
        [SerializeField] AudioClip Clip;
        [SerializeField] float Volume;
        [SerializeField] float PitchRange;
        [SerializeField] float VolumeRange;
        public override void ProjectileCollide(SpellProjectile projectile, Collision collision)
        {
            SoundManagerSO.PlayClipAtPoint(Clip, collision.GetContact(0).point, Volume, PitchRange, VolumeRange);
        }

        public override void ProjectileExpire(SpellProjectile projectile)
        {
            SoundManagerSO.PlayClipAtPoint(Clip, projectile.transform.position, Volume, PitchRange, VolumeRange);
        }

        public override void ProjectileTriggerEnter(SpellProjectile projectile, Collider other)
        {
            SoundManagerSO.PlayClipAtPoint(Clip, projectile.transform.position, Volume, PitchRange, VolumeRange);
        }

        public override void ProjectileTriggerExit(SpellProjectile projectile, Collider other)
        {
            SoundManagerSO.PlayClipAtPoint(Clip, projectile.transform.position, Volume, PitchRange, VolumeRange);
        }

        public override void ProjectileTriggerStay(SpellProjectile projectile, Collider other)
        {
            SoundManagerSO.PlayClipAtPoint(Clip, projectile.transform.position, Volume, PitchRange, VolumeRange);
        }
    }
    [Serializable]
    public class SpellProjectile_AddForce : SpellProjectileCallbackAction
    {
        public override void ProjectileCollide(SpellProjectile projectile, Collision collision)
        {
            throw new NotImplementedException();
        }

        public override void ProjectileExpire(SpellProjectile projectile)
        {
            throw new NotImplementedException();
        }

        public override void ProjectileTriggerEnter(SpellProjectile projectile, Collider other)
        {
            throw new NotImplementedException();
        }

        public override void ProjectileTriggerExit(SpellProjectile projectile, Collider other)
        {
            throw new NotImplementedException();
        }

        public override void ProjectileTriggerStay(SpellProjectile projectile, Collider other)
        {
            throw new NotImplementedException();
        }
    }
    [Serializable]
    public class SpellProjectile_DealDamage : SpellProjectileCallbackAction
    {
        [SerializeField] int Damage;
        public override void ProjectileCollide(SpellProjectile projectile, Collision collision)
        {
            if(collision.transform.TryGetComponent(out IDamageable targetDamageable))
            {
                targetDamageable.ApplyDamage(Damage);
            }
        }

        public override void ProjectileExpire(SpellProjectile projectile)
        {
            Debug.LogError("What am I supposed to deal damage to? Expire callback doesn't work");
        }

        public override void ProjectileTriggerEnter(SpellProjectile projectile, Collider other)
        {
            if (other.attachedRigidbody)
            {
                if (other.attachedRigidbody.TryGetComponent(out IDamageable targetDamageable))
                {
                    targetDamageable.ApplyDamage(Damage);
                } 
            }
        }

        public override void ProjectileTriggerExit(SpellProjectile projectile, Collider other)
        {
            if (other.attachedRigidbody)
            {
                if (other.attachedRigidbody.TryGetComponent(out IDamageable targetDamageable))
                {
                    targetDamageable.ApplyDamage(Damage);
                }
            }
        }

        public override void ProjectileTriggerStay(SpellProjectile projectile, Collider other)
        {
            if (other.attachedRigidbody)
            {
                if (other.attachedRigidbody.TryGetComponent(out IDamageable targetDamageable))
                {
                    targetDamageable.ApplyDamage(Damage);
                }
            }
        }
    }
    [Serializable]
    public class SpellProjectile_DebugInfo : SpellProjectileCallbackAction
    {
        public override void ProjectileCollide(SpellProjectile projectile, Collision collision)
        {
            Debug.Log($"The projectile of {projectile.gameObject.name} has collided with {collision.transform.gameObject.name}");
        }

        public override void ProjectileExpire(SpellProjectile projectile)
        {
            Debug.Log($"The projectile of {projectile.gameObject.name} has expired and this method is being called");
        }

        public override void ProjectileTriggerEnter(SpellProjectile projectile, Collider other)
        {
            Debug.Log($"The projectile of {projectile.gameObject.name} has TriggerEntered with {other.transform.gameObject.name}");

        }

        public override void ProjectileTriggerExit(SpellProjectile projectile, Collider other)
        {
            Debug.Log($"The projectile of {projectile.gameObject.name} is TriggerExiting with {other.transform.gameObject.name}");

        }

        public override void ProjectileTriggerStay(SpellProjectile projectile, Collider other)
        {
            Debug.Log($"The projectile of {projectile.gameObject.name} has TriggerStaying with {other.transform.gameObject.name}");

        }
    }
    [Serializable]
    public class SpellProjectile_DestroySelf : SpellProjectileCallbackAction
    {
        public override void ProjectileCollide(SpellProjectile projectile, Collision collision)
        {
            projectile.DestroyProjectile();
        }

        public override void ProjectileExpire(SpellProjectile projectile)
        {
            projectile.DestroyProjectile();
        }

        public override void ProjectileTriggerEnter(SpellProjectile projectile, Collider other)
        {
            projectile.DestroyProjectile();
        }

        public override void ProjectileTriggerExit(SpellProjectile projectile, Collider other)
        {
            projectile.DestroyProjectile();
        }

        public override void ProjectileTriggerStay(SpellProjectile projectile, Collider other)
        {
            projectile.DestroyProjectile();
        }
    }
}