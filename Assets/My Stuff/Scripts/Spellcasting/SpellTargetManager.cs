namespace AgeOfEnlightenment.Spellcasting
{
    using System.Collections.Generic;
    using System.Linq;
    using UnityEngine;
    using static UnityEngine.EventSystems.EventTrigger;
    public struct SpellTarget
    {
        public bool Valid => Entity != null || Transform != null || Point != Vector3.zero;
        public Entity Entity;
        public Transform Transform;
        public Vector3 Point;

        public SpellTarget(Entity entity)
        {
            Entity = entity;
            Transform = entity.transform;
            Point = entity.transform.position;
        }
        public SpellTarget(Transform transform)
        {
            Entity = null;
            Transform = transform;
            Point = transform.position;
        }
        public SpellTarget(Vector3 worldPoint)
        {
            Entity = null;
            Transform = null;
            Point = worldPoint;
        }
    }
    public static class SpellTargetManager
	{
		public static SpellTarget[] GetTargets(TargetingSettings settings, SpellActionContext context)
		{
			//Normally there would be a big switch statement thing here. But for now we go with BASIC
			switch (settings.Method)
			{
				case TargetMethod.Raycast:

					break;
                case TargetMethod.Raycast_Area:
                    break;
                case TargetMethod.Arc:
                    break;
                case TargetMethod.Arc_Area:
                    break;
                case TargetMethod.SphereCast:
                    return SphereCast(settings, context);
				case TargetMethod.BoxCast:
                    return BoxCast(settings, context);
				case TargetMethod.OverlapSphere:

					break;
				case TargetMethod.OverlapBox:

					break;
			}
            return new SpellTarget[0];
		}

		
		static SpellTarget[] SphereCast(TargetingSettings settings, SpellActionContext context)
		{
			Transform origin = null;
			Vector3 direction = Vector3.zero;

			switch (settings.Source)
			{
				case TargetSource.Caster:
					Debug.Log("Whoops! This source isnt set up yet");
					break;
				case TargetSource.CastOrigin:
					origin = context.CastOrigin;
					break;
				case TargetSource.PlayerView:
					origin = Camera.main.transform;

					break;
			}

			switch (settings.Direction)
			{
				case SpellShootDirection.Left:
                    direction = -origin.right;
                    break;
				case SpellShootDirection.Right:
                    direction = origin.right;
                    break;
				case SpellShootDirection.Up:
                    direction = origin.up;
                    break;
				case SpellShootDirection.Down:
					direction = -origin.up;
					break;
				case SpellShootDirection.Forward:
                    direction = origin.forward;
                    break;
				case SpellShootDirection.Back:
					direction = -origin.forward;
					break;
				case SpellShootDirection.PlayerDirection:
					direction = Camera.main.transform.forward;
					break;
				case SpellShootDirection.PlayerDirectionWithCastVelocity:
                    Debug.Log("Whoops! This direction isnt set up yet");
                    break;
			}

			var hitTargets = ConvertHitsToTargets(Physics.SphereCastAll(origin.position, settings.CastSize, direction, settings.CastDistance, ~settings.IgnoredLayers), settings.Type);


			if (hitTargets.Count == 0)
				return new SpellTarget[0];

			if(settings.SelectionCriteria == TargetSelectionCriteria.Closest || settings.SelectionCriteria == TargetSelectionCriteria.Furthest)
			{
				//If we need to worry about the distance to the entities we sort them by distance to the source
				hitTargets.Sort((ent1, ent2) =>
				{
					float distTo1 = Vector3.Distance(origin.position, ent1.Point);
					float distTo2 = Vector3.Distance(origin.position, ent2.Point);

					if (distTo1 < distTo2)
						return -1;
					else if (distTo1 > distTo2)
						return 1;
					else
						return 0;
				});
			}

            switch (settings.SelectionCriteria)
            {
                case TargetSelectionCriteria.Closest:
                    return new SpellTarget[] { hitTargets[0] };
                case TargetSelectionCriteria.Furthest:
                    return new SpellTarget[] { hitTargets.Last() };
                case TargetSelectionCriteria.All:
                    return hitTargets.ToArray();
            }

            return new SpellTarget[0];
        }
        static SpellTarget[] BoxCast(TargetingSettings settings, SpellActionContext context)
        {
            Transform origin = null;
            Vector3 direction = Vector3.zero;

            switch (settings.Source)
            {
                case TargetSource.Caster:
                    Debug.Log("Whoops! This source isnt set up yet");
                    break;
                case TargetSource.CastOrigin:
                    origin = context.CastOrigin;
                    break;
                case TargetSource.PlayerView:
                    origin = Camera.main.transform;

                    break;
            }

            switch (settings.Direction)
            {
                case SpellShootDirection.Left:
                    direction = -origin.right;
                    break;
                case SpellShootDirection.Right:
                    direction = origin.right;
                    break;
                case SpellShootDirection.Up:
                    direction = origin.up;
                    break;
                case SpellShootDirection.Down:
                    direction = -origin.up;
                    break;
                case SpellShootDirection.Forward:
                    direction = origin.forward;
                    break;
                case SpellShootDirection.Back:
                    direction = -origin.forward;
                    break;
                case SpellShootDirection.PlayerDirection:
                    direction = Camera.main.transform.forward;
                    break;
                case SpellShootDirection.PlayerDirectionWithCastVelocity:
                    Debug.Log("Whoops! This direction isnt set up yet");
                    break;
            }

            var hitTargets = ConvertHitsToTargets(Physics.BoxCastAll(origin.position, Vector3.one * settings.CastSize, direction, Quaternion.identity, settings.CastDistance, ~settings.IgnoredLayers), settings.Type);

            //If we didnt actually hit anything that would count for our criteria then we return an empty array
            if (hitTargets.Count == 0)
                return new SpellTarget[0];

            if (settings.SelectionCriteria == TargetSelectionCriteria.Closest || settings.SelectionCriteria == TargetSelectionCriteria.Furthest)
            {
                //If we need to worry about the distance to the entities we sort them by distance to the source
                hitTargets.Sort((ent1, ent2) =>
                {
                    float distTo1 = Vector3.Distance(origin.position, ent1.Transform.position);
                    float distTo2 = Vector3.Distance(origin.position, ent2.Transform.position);

                    if (distTo1 < distTo2)
                        return -1;
                    else if (distTo1 > distTo2)
                        return 1;
                    else
                        return 0;
                });
            }


            switch (settings.SelectionCriteria)
            {
                case TargetSelectionCriteria.Closest:
                    return new SpellTarget[] { hitTargets[0] };
                case TargetSelectionCriteria.Furthest:
                    return new SpellTarget[] { hitTargets.Last() };
                case TargetSelectionCriteria.All:
                    return hitTargets.ToArray(); 
            }

            //If we are somehow hitting this point then something went wrong and we return an empty array
            return new SpellTarget[0];
        }

        static List<SpellTarget> ConvertHitsToTargets(RaycastHit[] hits, TargetType requestedType)
        {
            List<SpellTarget> hitTargets = new();
            HashSet<SpellTarget> seenTargets = new();
            switch (requestedType)
            {
                case TargetType.Entity:
                    foreach (var hit in hits)
                    {
                        if (hit.transform.TryGetComponent(out Entity entity))
                        {
                            //This sort of method returns true if the item could be added to the HashSet. Meaning if it's already in the list then it would return false
                            if (seenTargets.Add(new(entity)))
                            {
                                hitTargets.Add(new(entity));
                            }
                        }
                    }
                    break;
                case TargetType.Point:
                    foreach (var hit in hits)
                    {
                        if (seenTargets.Add(new(hit.point)))
                        {
                            hitTargets.Add(new(hit.point));
                        }
                    }
                    break;
            }
            
            return hitTargets;
        }
	}
}