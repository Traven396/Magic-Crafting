namespace AgeOfEnlightenment.Spellcasting
{
    using Alchemy.Inspector;
    using DG.Tweening;
    using FoxheadDev.GestureDetection;
    using System;
    using System.Collections.Generic;
    using System.Xml.Linq;
    using UnityEngine;


    public enum SpellButton { Primary, Secondary, Tertiary }
    public enum RouteEventType
    {
        ButtonPressed,
        ButtonReleased,
        GestureRecognized,
        ChargeTimeReached
    }

    
    public enum SpellShootDirection { Left, Right, Up, Down, Forward, Back, PlayerDirection, PlayerDirectionWithCastVelocity }
    


    //This is a way for in the inspector for me to designate what kind of gesture I want to have the player perform.
    //Maybe in the future I can make this more beginner friendly? But for now I know what the different spaces are and everything
    [Serializable]
    public class GestureSpec
    {
        [Tooltip("Slash means local-Y (Thumb)" + "\n" + "Punch means local-Z (Fingers)" + "\n" + "Push means local-X (Palm: Right = +)")]
        [SerializeField] GestureType _gestureType;
        bool isFlick => _gestureType == GestureType.Flick;
        [SerializeField] GestureDirection _direction;
        [HideIf("isFlick")] [SerializeField] GestureVelocitySpace _velocitySpace;

        [SerializeField] bool _overrideMinimumSpeed;

        [ShowIf("_overrideMinimumSpeed")]
        [SerializeField] float _minimumSpeed;


        public GestureType Type => _gestureType;
        public GestureDirection Direction => _direction;
        public GestureVelocitySpace VelocitySpace => _velocitySpace;
        public bool OverrideSpeed => _overrideMinimumSpeed;
        public float MinimumSpeed => _minimumSpeed;

        public bool GestureMatches(GestureSpec other)
        {
            if (other == null) return false;
            if (_gestureType != other._gestureType) return false;
            //The flick gesture only needs to read in the Self space, so if we are setting it to flick we dont need to check the velocity space
            if (_gestureType != GestureType.Flick && _velocitySpace != other._velocitySpace) return false;
            if (_direction != other._direction) return false;
            if (_overrideMinimumSpeed != other._overrideMinimumSpeed) return false;
            if (_overrideMinimumSpeed && !Mathf.Approximately(_minimumSpeed, other._minimumSpeed)) return false;

            return true;
        }

        public bool IsValid()
        {
            if (_overrideMinimumSpeed && _minimumSpeed <= 0f) return false;

            return true;
        }

        public string GetKey()
        {
            if (_gestureType != GestureType.Flick)
                return $"{_gestureType}|{_velocitySpace}|{_direction}|{_overrideMinimumSpeed}|{_minimumSpeed}";
            else
                return $"{_gestureType}|{_direction}|{_overrideMinimumSpeed}|{_minimumSpeed}";
        }
    }


    // A way to have a universal way of firing manual events to the spell.
    public struct RouteEvent
    {
        public RouteEventType Type { get; }
        public SpellButton Button { get; }
        public GestureSpec Gesture { get; }

        private RouteEvent(RouteEventType type, SpellButton button, GestureSpec gesture)
        {
            Type = type;
            Button = button;
            Gesture = gesture;
        }

        public static RouteEvent ButtonPressed(SpellButton button) => new RouteEvent(RouteEventType.ButtonPressed, button, null);
        public static RouteEvent ButtonReleased(SpellButton button) => new RouteEvent(RouteEventType.ButtonReleased, button, null);
        public static RouteEvent GestureRecognized(GestureSpec gesture) => new RouteEvent(RouteEventType.GestureRecognized, default, gesture);
        public static RouteEvent ChargeReached() => new RouteEvent(RouteEventType.ChargeTimeReached, default, null);
    }


    #region Targeting

    public enum TargetMethod
    {
        Raycast,
        SphereCast,
        CapsuleCast,
        BoxCast,
        OverlapSphere,
        OverlapBox,
        OverlapCapsule
    }
    public enum TargetSelection
    {
        ClosestEntity,
        FurthestEntity,
        AllEntity,
        Point
    }
    public enum TargetSource
    {
        Caster,
        CastOrigin,
        PlayerView
    }

    //At some point I will add target filters so that things can be more complex. Like "non-player" and it would be all others
    //But for now we keep it simple

    [Serializable]
    public struct TargetingSettings
    {
        public EntityType EntityFilter;
        public TargetMethod Method;
        public TargetSource Source;
        public SpellShootDirection Direction;
        public TargetSelection Selection;
        public LayerMask IgnoredLayers;
        

        bool sizedType => Method != TargetMethod.Raycast;
        bool distanceType => Method != TargetMethod.OverlapSphere || Method != TargetMethod.OverlapCapsule || Method != TargetMethod.OverlapBox;
        [Space(10)]
        [ShowIf("distanceType")] public float CastDistance;
        [ShowIf("sizedType")] public float CastSize;

    }

    #endregion
    
    [Serializable]
	public class RouteStep
	{
        //A route step is a new 'step' in the spell. Obviously
        //Basically every unique action the player must do when casting the spell.

        //For example
        // Press Trigger -> Punch wand forward -> Slash wand down -> Release trigger

        //All of the above would be unique RouteStep, and for each we can specify those triggers in here.
        //ALSO we can designate actions that happen when the RouteStep starts and when it finishes, that way we can play audio or spawn necessary objects as needed for the spells
        [Header("Identity")]
        [SerializeField] string _name;
        [SerializeField] float _cooldown;

        [Header("Entry Triggers")]
        [SerializeField] private RouteEventType _eventType;

        bool buttonEventType => _eventType == RouteEventType.ButtonPressed || _eventType == RouteEventType.ButtonReleased;
        [SerializeField] [ShowIf("buttonEventType")] SpellButton _button;

        bool gestureEventType => _eventType == RouteEventType.GestureRecognized;
        [SerializeField] [ShowIf("gestureEventType")] GestureSpec _gesture;

        bool chargeEventType => _eventType == RouteEventType.ChargeTimeReached;
        [SerializeField][ShowIf("chargeEventType")] float _requiredCharge;

        [ListViewSettings(ShowBoundCollectionSize = false)]
        [SerializeField] List<SpellButton> RequiredButtonsToBeHeld;
        [Tooltip("Optionally we can have some routes have a time limit on them. If this is set to 0 the route can last forever though")]
        [SerializeField] float _timeoutSeconds;


        [Header("Actions")]
        [ListViewSettings(ShowBoundCollectionSize = false)]
        [SerializeField] List<RouteStepAction> _onStartedActions;

        [ListViewSettings(ShowBoundCollectionSize = false)]
        [SerializeField] List<RouteStepAction> _onCompletionActions;




        [Header("Branching Paths")]
        [SerializeField] bool _finalStep;
        [ListViewSettings (ShowBoundCollectionSize = false)]
        [HideIf("_finalStep")] [SerializeField] List<RouteStep> _nextSteps;








        public string Name => _name;
        public float Cooldown => _cooldown;
        public RouteEventType EventType => _eventType;
        public GestureSpec Gesture => _gesture;
        public float RequiredChargeSeconds => _requiredCharge;
        public float TimeoutSeconds => _timeoutSeconds;
        public bool FinalStep => _finalStep;
        public IReadOnlyList<RouteStepAction> OnStepStartActions => _onStartedActions;
        public IReadOnlyList<RouteStepAction> OnStepCompletedActions => _onCompletionActions;
        public IReadOnlyList<RouteStep> NextSteps => _nextSteps;


        public bool StepMatch(RouteEvent routeEvent, HashSet<SpellButton> heldButtons)
        {
            if (routeEvent.Type != _eventType) return false;
            if (_eventType == RouteEventType.ButtonPressed && routeEvent.Button != _button) return false;
            if (_eventType == RouteEventType.ButtonReleased && routeEvent.Button != _button) return false;
            if (_eventType == RouteEventType.GestureRecognized && (_gesture == null || routeEvent.Gesture == null || !_gesture.GestureMatches(routeEvent.Gesture))) return false;
            if (!RequiredButtonsAreHeld(heldButtons)) return false;

            return true;
        }
        public bool RequiredButtonsAreHeld(HashSet<SpellButton> heldButtons)
        {
            foreach (SpellButton requiredButton in RequiredButtonsToBeHeld)
            {
                if (!heldButtons.Contains(requiredButton)) return false;
            }

            return true;
        }

        public bool IsValid()
        {
            if (_eventType == RouteEventType.GestureRecognized && (_gesture == null || !_gesture.IsValid())) return false;
            if (_eventType == RouteEventType.ChargeTimeReached && _requiredCharge < 0f) return false;
            if (!_finalStep && _nextSteps.Count == 0) return false;

            foreach (RouteStepAction action in _onCompletionActions)
            {
                if (action == null || !action.IsValid()) return false;
            }

            foreach (RouteStepAction action in _onStartedActions)
            {
                if (action == null || !action.IsValid()) return false;
            }

            foreach (RouteStep nextStep in _nextSteps)
            {
                if (nextStep == null || !nextStep.IsValid()) return false;
            }

            return true;
        }


        public void GatherPossibleGestures(List<GestureSpec> output)
        {
            if (_eventType == RouteEventType.GestureRecognized && _gesture != null) output.Add(_gesture);

            foreach (RouteStep nextStep in _nextSteps)
            {
                if (nextStep != null) nextStep.GatherPossibleGestures(output);
            }
        }

    }

}