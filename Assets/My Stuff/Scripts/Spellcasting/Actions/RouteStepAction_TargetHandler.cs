namespace AgeOfEnlightenment.Spellcasting { 
    using UnityEngine;

    public class RouteStepAction_TargetHandler : IRouteStepActionHandler
    {
        public RouteStepActionType Type => RouteStepActionType.Targetting;

        public void Execute(RouteStepAction action, SpellActionContext context)
        {
            SpellTarget[] selectedTargets = null;

            switch (action.TargetAction)
            {
                case TargetAction.InstantTargetCheck:
                    selectedTargets = SpellTargetManager.GetTargets(action.TargetSettings, context);
                    break;
                case TargetAction.BeginActiveTargeting:

                    if(!action.Prefab.TryGetComponent<TargetIndicatorVisual>(out _))
                    {
                        Debug.LogError("The prefab for the target indicator does not have a TargetIndicatorVisual component attached. This is required for active targeting.");
                        return;
                    }

                    if(action.TargetSettings.Method == TargetMethod.Raycast || action.TargetSettings.Method == TargetMethod.Arc)
                    {
                        context.StartTargetVisual(action.Prefab.GetComponent<TargetIndicatorVisual>(), action.TargetSettings);
                    }
                    else
                    {
                        Debug.Log("I will need to implement the future active targeting methods for the other types of targetting. But for now we will just do the basic ones.");
                        //My idea is there would be a seperate prefab for the larger cast based active targettings. Work kind of like a flashlight beam.
                    }
                    break;
                case TargetAction.ConfirmActiveTargeting:
                    context.ConfirmTargetVisual();
                    break;
                case TargetAction.EndActiveTargeting:
                    context.ClearTargetVisual();
                    break;

            }

            if (selectedTargets != null && selectedTargets.Length > 0)
                context.SetRuntimeTarget(action.RuntimeKey, selectedTargets);
            else
            {
                Debug.Log("We did not receive a valid target so we are in a fail state currently.");
                context.SetRuntimeTarget(action.RuntimeKey, new SpellTarget[0]);
            }
        }
    }
}