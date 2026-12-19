namespace AgeOfEnlightenment.Spellcasting
{
    using System;
    using System.Collections.Generic;
    using FoxheadDev.GestureDetection;
    using Unity.XR.CoreUtils;
    using UnityEngine;
    using UnityEngine.XR.Interaction.Toolkit;
    using UnityEngine.XR.Interaction.Toolkit.Interactables;
    using UnityEngine.XR.Interaction.Toolkit.Interactors;

    public class WandGestureInput : MonoBehaviour
    {
        private class GestureProbe
        {
            public GestureSpec Specification;
            public Func<bool> Predicate;
            public bool WasMatching;

            public GestureProbe(GestureSpec specification, Func<bool> predicate)
            {
                Specification = specification;
                Predicate = predicate;
            }
        }

        [SerializeField] private Transform _wandTip;
        [SerializeField] private Transform _wandBase;

        Transform PlayerBody;
        XRGrabInteractable _interactable;

        private readonly Dictionary<string, GestureProbe> _gestureProbes = new Dictionary<string, GestureProbe>();

        private PhysicsTracker _physicsTracker;
        public event Action<GestureSpec> GestureRecognized;

        private void Awake()
        {
            _interactable = GetComponent<XRGrabInteractable>();
            PlayerBody = FindFirstObjectByType<XROrigin>().transform;

            EnsurePhysicsTracker();
        }
        private void OnEnable()
        {
            _interactable.selectEntered.AddListener(WandGrabbed);
            _interactable.selectExited.AddListener(WandDropped);

            GestureRecognized += DebugGesture;
        }
        private void OnDisable()
        {
            _interactable.selectEntered.RemoveListener(WandGrabbed);
            _interactable.selectExited.RemoveListener(WandDropped);

            GestureRecognized -= DebugGesture;
        }

        public void WandGrabbed(SelectEnterEventArgs args)
        {
            if(args.interactorObject.handedness != InteractorHandedness.Left)
            {
                //If the interactor that picked up the wand is Right handed or Neither
                _physicsTracker.LeftHanded = false;
            }
            else
            {
                //The tracker is left handed
                _physicsTracker.LeftHanded = true;
            }

            _physicsTracker.SetMainBody(PlayerBody);
        }
        public void WandDropped(SelectExitEventArgs args)
        {
            _physicsTracker.SetMainBody(null);
        }

        public PhysicsTracker GetTracker()
        {
            if (_physicsTracker == null)
                EnsurePhysicsTracker();

            return _physicsTracker;
        }
        void DebugGesture(GestureSpec spec)
        {
            //Debug.Log("LeftHand: " + _physicsTracker.LeftHanded +  " | Valid gesture: " + _physicsTracker.ViewSpaceVelocity.ToString("#.0") + " | Direction: " + spec.Direction);
        }
        private void Update()
        {
            if (_physicsTracker == null) return;

            _physicsTracker.Update(Time.deltaTime);


            foreach (GestureProbe gestureProbe in _gestureProbes.Values)
            {
                bool matchesNow = gestureProbe.Predicate();

                if (matchesNow && !gestureProbe.WasMatching) GestureRecognized?.Invoke(gestureProbe.Specification);

                gestureProbe.WasMatching = matchesNow;
            }
        }

        public void SetGestureSpecifications(IEnumerable<GestureSpec> gestureSpecifications)
        {
            if (!EnsurePhysicsTracker()) return;

            _gestureProbes.Clear();

            foreach (GestureSpec gestureSpecification in gestureSpecifications)
            {
                if (gestureSpecification == null || !gestureSpecification.IsValid()) continue;

                string key = gestureSpecification.GetKey();

                if (_gestureProbes.ContainsKey(key)) continue;


                /////////////////////////////////////////////////////////////////////////////////////////
                //Leaving an indicator here. We are returned a NamedCondition from CreatePredicatedGesture, but we are then just using its func for simplicities sake

                Func<bool> predicate = GestureTranslator.CreatePredicatedGesture(gestureSpecification, _physicsTracker).Item2;

                _gestureProbes.Add(key, new GestureProbe(gestureSpecification, predicate));
            }
        }

        private bool EnsurePhysicsTracker()
        {
            if (_physicsTracker != null) return true;

            if (_wandTip == null) _wandTip = transform;
            if (_wandTip == null) return false;

            _physicsTracker = new PhysicsTracker(_wandTip);
            _physicsTracker.SetSwirlBase(_wandBase);

            return true;
        }
    }
}