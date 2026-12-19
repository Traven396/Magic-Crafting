namespace AgeOfEnlightenment.Spellcasting
{
    using System.Collections.Generic;
    using UnityEngine;

    /// <summary>
    /// Dispatches route-step actions to the handler registered for each <see cref="RouteStepActionType"/>.
    /// </summary>
    public static class SpellRouteActionExecutor
    {
        static readonly Dictionary<RouteStepActionType, IRouteStepActionHandler> Handlers;

        static SpellRouteActionExecutor()
        {
            IRouteStepActionHandler[] handlers =
            {
                new RouteStepAction_DestroyObjectHandler(),
                new RouteStepAction_PlayAudioHandler(),
                new RouteStepAction_TargetHandler(),
                new RouteStepAction_LogMessageHandler(),
                new RouteStepAction_TweenObjectHandler(),
                new RouteStepAction_LaunchProjectileHandler(),
                new RouteStepAction_SpawnObjectHandler()
            };

            Handlers = new Dictionary<RouteStepActionType, IRouteStepActionHandler>(handlers.Length);

            foreach (IRouteStepActionHandler handler in handlers)
            {
                Handlers.Add(handler.Type, handler);
            }
        }

        public static void ExecuteActions(IReadOnlyList<RouteStepAction> actions, SpellActionContext context)
        {
            if (actions == null) return;

            foreach (RouteStepAction action in actions)
            {
                ExecuteAction(action, context);
            }
        }

        public static void ExecuteAction(RouteStepAction action, SpellActionContext context)
        {
            if (action == null) return;

            if (context == null) return;

            if (context.CastOrigin == null) return;

            if (!Handlers.TryGetValue(action.Type, out IRouteStepActionHandler handler))
                return;

            handler.Execute(action, context);
        }
    }
}
