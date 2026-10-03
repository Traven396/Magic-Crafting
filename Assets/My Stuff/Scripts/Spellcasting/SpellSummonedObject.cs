namespace AgeOfEnlightenment.Spellcasting
{
    using UnityEngine;

    public class SpellSummonedObject : MonoBehaviour
    {
        SpellcastingSession _ownerSession;
        float maxLifetime;

        float lifetimeTimer;


        bool timerActive = false;
        public void Activate(SpellcastingSession owner, float lifetime)
        {
            _ownerSession = owner;

            maxLifetime = lifetime;
            lifetimeTimer = lifetime;

            timerActive = true;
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