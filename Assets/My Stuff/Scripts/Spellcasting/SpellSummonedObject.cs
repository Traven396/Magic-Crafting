namespace AgeOfEnlightenment.Spellcasting
{
    using UnityEngine;
    using UnityEngine.Events;

    public class SpellSummonedObject : MonoBehaviour
    {
        public UnityEvent ActivateObjectEvent;
        SpellcastingSession _ownerSession;
        float maxLifetime;

        float lifetimeTimer;


        bool timerActive = false;
        public void Initialize(SpellcastingSession owner, float lifetime)
        {
            _ownerSession = owner;

            maxLifetime = lifetime;
            lifetimeTimer = lifetime;

            timerActive = true;
        }
        public void ActivateObject()
        {
            ActivateObjectEvent?.Invoke();
        }
        public void BeginCountdown()
        {
            timerActive = true;
        }
        public void PauseCountdown()
        {
            timerActive = false;
        }
        public void ResetCountdown()
        {
            lifetimeTimer = maxLifetime;
        }

        private void Update()
        {
            if (timerActive)
            {
                lifetimeTimer -= Time.deltaTime;

                if (lifetimeTimer <= 0)
                {
                    DestroySummon();
                }
            }

            
        }

        void DestroySummon()
        {
            if(_ownerSession != null)
            {

            }

            Destroy(gameObject);
        }
    }

}