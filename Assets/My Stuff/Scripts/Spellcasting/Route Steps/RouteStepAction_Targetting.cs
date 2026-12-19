namespace AgeOfEnlightenment.Spellcasting
{
    using Alchemy.Inspector;
    using System;
    using UnityEngine;

    //This is Targetting
    //It will be for setting targets in memory through various methods
    //Raycast location
    //Arc location
    //Target entity
    public enum TargetMethod
    {
        Raycast,
        Raycast_Area,
        Arc,
        Arc_Area,
        SphereCast,
        BoxCast,
        OverlapSphere,
        OverlapBox
    }
    public enum TargetType
    {
        Entity,
        Point
    }
    public enum TargetSelectionCriteria
    {
        Closest,
        Furthest,
        All
    }
    public enum TargetSource
    {
        Caster,
        CastOrigin,
        PlayerView,
        Object
    }

    //At some point I will add target filters so that things can be more complex. Like "non-player" and it would be all others
    //But for now we keep it simple

    [Serializable]
    public struct TargetingSettings
    {
        public TargetType Type;
        public EntityType EntityFilter;
        public TargetMethod Method;
        public TargetSource Source;
        public SpellShootDirection Direction;
        public TargetSelectionCriteria SelectionCriteria;
        public LayerMask IgnoredLayers;


        bool sizedType => Method != TargetMethod.Raycast;
        bool distanceType => Method != TargetMethod.OverlapSphere || Method != TargetMethod.OverlapBox;
        [Space(10)]
        [ShowIf("distanceType")] public float CastDistance;
        [ShowIf("sizedType")] public float CastSize;

    }
    
    public enum TargetAction
    {
        //This would be for quick sphere casts, or instant things that only care about the closest entity or the first one hit
        InstantTargetCheck,
        //This is for if the player can actively choose which target they want. Like with choosing a location and confirming, or aiming for one to be highlighted
        BeginActiveTargeting,
        //This finishes active targeting. It would either confirm a target and save it. Or it would cancel the active casting because we did not get a target
        ConfirmActiveTargeting,
        EndActiveTargeting
    }
    public partial class RouteStepAction
	{
        [SerializeField] bool _cancelSpellIfTargetFail;
        [SerializeField] TargetAction _targetAction;
        [SerializeField] TargetingSettings _targetSettings;


        public bool CancelSpellIfTargetFail => _cancelSpellIfTargetFail;
        public TargetAction TargetAction => _targetAction;
        public TargetingSettings TargetSettings => _targetSettings;
    }
}