namespace AgeOfEnlightenment.Spellcasting
{
    using Alchemy.Inspector;
    using UnityEngine;

    public partial class RouteStepAction
    {

        bool audioType => _type == RouteStepActionType.PlayAudio;

        [Header("Audio Settings")]
        [ShowIf("audioType")][SerializeField] AudioClip _audioClip;
        [ShowIf("audioType")][SerializeField] float _volume;
        [ShowIf("audioType")][SerializeField] bool _loopAudio;
        [Tooltip("The Key for the object the looped audio should follow. If left blank then it will attach to the cast origin")]
        [ShowIf("_loopAudio")][SerializeField] string _loopAudioParentKey;


        public AudioClip AudioClip => _audioClip;
        public float Volume => _volume;

        public bool LoopAudio => _loopAudio;
        public string LoopAudioParentKey => _loopAudioParentKey;
    }
}