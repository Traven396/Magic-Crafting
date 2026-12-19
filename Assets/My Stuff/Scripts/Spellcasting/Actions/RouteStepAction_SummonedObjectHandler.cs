namespace AgeOfEnlightenment.Spellcasting
{
    using UnityEngine;

    
    public class RouteStepAction_SummonedObjectHandler : IRouteStepActionHandler
    {
        

        public RouteStepActionType Type => RouteStepActionType.Affect_SummonedObject;

        public void Execute(RouteStepAction action, SpellActionContext context)
        {
            if (context.ParentSession == null)
            {
                Debug.LogError("AffectSummonedObject can only run after a SpellcastingSession has started.");
                return;
            }

            SpellSummonedObject target;

            if(context.TryGetRuntimeObject(action.RuntimeKey, out GameObject runtime))
            {
                target = runtime.GetComponent<SpellSummonedObject>();

                if (!target)
                {
                    Debug.LogError("SpellTarget object does not have SpellSummonedObject");
                    return;
                }
            }
            else
            {
                Debug.LogError("There is no runtime object with that key");
                return;
            }


            switch (action.SummonedObjectAction)
            {
                case SummonedObjectAction.Initialize:
                    target.Initialize(context.ParentSession, action.SummonedObjectLifetime);
                    break;
                case SummonedObjectAction.Start_Timer:
                    target.BeginCountdown();
                    break;
                case SummonedObjectAction.Pause_Timer:
                    target.PauseCountdown();
                    break;
                case SummonedObjectAction.Reset_Timer:
                    target.ResetCountdown();
                    break;
                case SummonedObjectAction.Activate:
                    target.ActivateObject();
                    break;
            }
        }
    }

}