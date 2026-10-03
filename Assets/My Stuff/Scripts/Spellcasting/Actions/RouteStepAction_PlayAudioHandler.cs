namespace AgeOfEnlightenment.Spellcasting
{
	using UnityEngine;

    public class RouteStepAction_PlayAudioHandler : IRouteStepActionHandler
    {
        public RouteStepActionType Type => RouteStepActionType.PlayAudio;

        public void Execute(RouteStepAction action, SpellActionContext context)
        {
            if (action.LoopAudio)
            {
                if (string.IsNullOrEmpty(action.LoopAudioParentKey))
                {
                    context.SetRuntimeObject(action.RuntimeKey, SoundManagerSO.PlayLoopingClipAsChild(action.AudioClip, context.CastOrigin, action.Volume, 0.06f, 0.06f));
                }
                else
                {
                    if (context.TryGetRuntimeObject(action.LoopAudioParentKey, out GameObject audioParent))
                    {
                        context.SetRuntimeObject(action.RuntimeKey, SoundManagerSO.PlayLoopingClipAsChild(action.AudioClip, audioParent.transform, action.Volume, 0.06f, 0.06f));
                    }
                    else
                    {
                        Debug.LogError("We cannot find a runtime object with the key " + action.LoopAudioParentKey);
                        return;
                    }
                }
            }
            else
            {
                SoundManagerSO.PlayClipAtPoint(action.AudioClip, context.CastOrigin.position, action.Volume, 0.06f, 0.06f);
            }
        }
    }

}