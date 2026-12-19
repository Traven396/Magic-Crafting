namespace AgeOfEnlightenment.Spellcasting
{
    using System.Collections.Generic;
    using System.Linq;
    using UnityEngine;

    public class SpellProjectile : MonoBehaviour
    {
        public bool RigidbodyMotion;
        [SerializeField] Transform TrailParent;
        SpellcastingSession _ownerSession;
        bool _hasResolved;


        List<SpellProjectileBehaviourModifier> _modifiers = new();

        public Vector3 MovementDirection { get; private set; }

        Rigidbody _rigidbody;
        Entity _currentTarget;
        float _speed;


        public Entity CurrentTarget => _currentTarget;
        public float Speed => _speed;
        public Rigidbody Rigidbody => _rigidbody;


        float longestTrail;

        private void Awake()
        {
            GetComponent<Collider>().enabled = false;

            if (TrailParent)
            {
                var childTrails = TrailParent.GetComponentsInChildren<TrailRenderer>();

                longestTrail = childTrails.Max(tr => tr.time);
            }
        }

        public void ActivateAndLaunch(SpellcastingSession session, Vector3 shootDirection, float speed, float lifeTime, List<SpellProjectileBehaviourModifier> modifiers, SpellTarget target = new SpellTarget())
        {
            _ownerSession = session;

            _speed = speed;

            transform.parent = null;

            _modifiers = new(modifiers);

            MovementDirection = shootDirection;

            if (RigidbodyMotion)
            {
                if (!_rigidbody) _rigidbody = GetComponent<Rigidbody>();

                if (!_rigidbody)
                {
                    Debug.LogError($"{name} doesn't have a Rigidbody and wants that kind of motion");
                    return;
                }

                _rigidbody.isKinematic = false;

                _rigidbody.linearVelocity = shootDirection.normalized * speed;
            }


            Invoke(nameof(DestroyProjectile), lifeTime);

            GetComponent<Collider>().enabled = true;

            if (target.Valid)
                _currentTarget = target.Entity;



            _modifiers.ForEach(mod => mod.Launch(this));
        }

        private void Update()
        {
            _modifiers.ForEach(mod => mod.Tick(this, Time.deltaTime));

            if (!RigidbodyMotion)
            {
                transform.position += _speed * Time.deltaTime * MovementDirection;
            }
        }
        private void LateUpdate()
        {
            _modifiers.ForEach(mod => mod.LateTick(this, Time.deltaTime));
        }


        public void DestroyProjectile()
        {
            if(TrailParent)
            {
                TrailParent.parent = null;

                Destroy(TrailParent.gameObject, longestTrail);
            }

            Destroy(gameObject);
        }

        private void OnCollisionEnter(Collision collision)
        {
            //We only want to call the collision method once for this projectile
            if (_hasResolved) return;

            _hasResolved = true;
            _ownerSession.Notify_ProjectileHit(this, collision);
        }
        private void OnTriggerEnter(Collider other)
        {
            _ownerSession.Notify_ProjectileTriggerEnter(this, other);
        }
        private void OnTriggerStay(Collider other)
        {
            _ownerSession.Notify_ProjectileTriggerStay(this, other);    
        }
        private void OnTriggerExit(Collider other)
        {
            _ownerSession.Notify_ProjectileTriggerExit(this, other);
        }
        private void OnDestroy()
        {
            if (_hasResolved) return;

            _hasResolved = true;

            if(_ownerSession != null) _ownerSession.Notify_ProjectileExpire(this);
        }
    }

}