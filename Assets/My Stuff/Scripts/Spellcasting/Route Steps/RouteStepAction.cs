namespace AgeOfEnlightenment.Spellcasting
{
    using Alchemy.Inspector;
    using System;
    using UnityEngine;

    public enum RouteStepActionType
    {
        None,
        Custom,
        DestroyObject,
        PlayAudio,
        LaunchProjectile,
        LogMessage,
        TweenObject,
        LaunchProjectileBurst,
        SpawnObject,
        Affect_SummonedObject,
        Targetting
    }


    [Serializable]
    public partial class RouteStepAction
    {

        //These are the actions that can happen when a route is reached or finished.
        //They allow for progressive changes to the spell as the player "moves" through it
        [HideInInspector] public string name = "";
        
        [OnValueChanged("ChangeNameStringForOrganization")]
        [SerializeField] RouteStepActionType _type;

        [AssetsOnly][SerializeField] GameObject _objectPrefab;

        
        bool debugType => _type == RouteStepActionType.LogMessage;
        // ^ all of these are variables I need to designate so I can only have parts of the settings appear that are necessary to what the Action is doing. It is merely to just make it look nice
        //very tedious to set up though ngl

        [ShowIf("taggedItemType")] [SerializeField] string _runtimeKey = "Preview";
        [SerializeField] string _secondRuntimeKey = "Second Preview";

        [Header("Debug Settings")]
        [ShowIf("debugType")] [SerializeField] string _message;
        
        public RouteStepActionType Type => _type;

        public string RuntimeKey => _runtimeKey;
        public string SecondRuntimeKey => _secondRuntimeKey;

        public GameObject Prefab => _objectPrefab;



        public string Message => _message;


        public bool IsValid()
        {
            if (_type == RouteStepActionType.SpawnObject && _objectPrefab == null) return false;
            if (_type == RouteStepActionType.LaunchProjectile && _projectileSpeed <= 0f) return false;
            if (_type == RouteStepActionType.LaunchProjectile && _projectileLifetime <= 0f) return false;
            if (_type == RouteStepActionType.Targetting && TargetAction == TargetAction.BeginActiveTargeting && TargetSettings.Type != TargetType.Point) return false;

            if(audioType && !_audioClip)
            {
                Debug.LogError("No audio clip in step");
                return false;
            }

            return true;
        }
        //This method is called whenever the Type variable is changed, and it sets the name variable to what we want it to be so that it shows in the list
        void ChangeNameStringForOrganization(RouteStepActionType _newType)
        {
            name = _newType.ToString();
        }
    }

}