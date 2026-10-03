namespace AgeOfEnlightenment.Spellcasting
{
    using Alchemy.Inspector;
    using DG.Tweening;
    using System;
    using UnityEngine;


    public enum RouteTweenValue
    {
        Scale,
        Local_Position,
        World_Position,
        Rotation
    }
    public enum RouteTweenAction
    {
        Add, //Increase the value by this amount
        Subtract, //Lower the value by the amount
        To, //Change directly to this value no matter the starting value
        From, //Change from this value back to start
        Punch, //Punch the object, causing it to spring back and forth
        Shake //Shakes the object, causing random changes to the value
    }

    [Serializable]
    public struct RouteTweenSettings
    {
        public string TweenKey;
        [Space(10)]
        public RouteTweenValue Value;
        public RouteTweenAction Action;
        [Space(10)]
        public bool SeperateAxis;

        [HideIf("SeperateAxis")] public float ChangeValue;
        [ShowIf("SeperateAxis")] public Vector3 ChangeVector;

        [Space(10)]
        public float Duration;
        public bool Loop;
        [ShowIf("Loop")] public LoopType LoopType;
    }


    public partial class RouteStepAction
    {

        bool tweenType => _type == RouteStepActionType.TweenObject;

        [Header("Tween Settings")]
        [ShowIf("tweenType")][SerializeField] RouteTweenSettings _tweenSettings;



        public RouteTweenSettings TweenSettings => _tweenSettings;
    }
}