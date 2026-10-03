namespace AgeOfEnlightenment.Spellcasting
{
    using UnityEngine;

    public class RouteStepAction_DestroyObjectHandler : IRouteStepActionHandler
    {
        public RouteStepActionType Type => RouteStepActionType.DestroyObject;

        public void Execute(RouteStepAction action, SpellActionContext context)
        {
            context.DestroyRuntimeObject(action.RuntimeKey);
        }

        
    }

}