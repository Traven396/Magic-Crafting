namespace AgeOfEnlightenment.Spellcasting
{
    using UnityEngine;

    public class RouteStepAction_LogMessageHandler : IRouteStepActionHandler
    {
        public RouteStepActionType Type => RouteStepActionType.LogMessage;

        public void Execute(RouteStepAction action, SpellActionContext context)
        {
            Debug.Log(action.Message);
        }
    }

}