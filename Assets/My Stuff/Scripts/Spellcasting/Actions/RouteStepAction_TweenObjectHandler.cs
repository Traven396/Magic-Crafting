namespace AgeOfEnlightenment.Spellcasting
{
    using DG.Tweening;
    using UnityEngine;

    public class RouteStepAction_TweenObjectHandler : IRouteStepActionHandler
    {
        public RouteStepActionType Type => RouteStepActionType.TweenObject;

        public void Execute(RouteStepAction action, SpellActionContext context)
        {
            Tweener createdTween = TweenTranslator.CreateTweener(action, context);

            if (createdTween != null)
            {
                context.SetRuntimeTween(action.TweenSettings.TweenKey, createdTween);
            }
        }
    }

}