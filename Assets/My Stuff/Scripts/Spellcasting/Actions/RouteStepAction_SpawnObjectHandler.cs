namespace AgeOfEnlightenment.Spellcasting
{
    using UnityEngine;

    public class RouteStepAction_SpawnObjectHandler : IRouteStepActionHandler
    {
        public RouteStepActionType Type => RouteStepActionType.SpawnObject;
        public void Execute(RouteStepAction action, SpellActionContext context)
        {
            //At this point we know that the action is of SpawnObject type. We now need to take actually figure out what we are spawning and where

            //We need to figure out where we are spawning the object, then call the appropriate method passing through where it will be
            Vector3 objectSpawnLocation = SpellActionHelpers.GetSpawnLocation(action, context);

            GameObject spawnedObject = SpellActionHelpers.SpawnObject(action);

            //Debug.DrawLine(spawnedObject.transform.position, objectSpawnLocation, Color.red, 10);

            spawnedObject.transform.position = objectSpawnLocation;


            if (action.ChildOfSpawnpoint)
            {
                switch (action.SpawnLocation)
                {
                    case ObjectSpawnLocation.Cast_Origin:
                        spawnedObject.transform.parent = context.CastOrigin;
                        break;
                    case ObjectSpawnLocation.Caster:

                        break;
                    case ObjectSpawnLocation.Target:

                        break;
                }
            }

            if (action.RotateTowardsSpawnPoint)
            {
                Transform targetTransform = null;
                switch (action.SpawnLocation)
                {
                    case ObjectSpawnLocation.Cast_Origin:
                        targetTransform = context.CastOrigin;
                        break;
                    case ObjectSpawnLocation.Caster:
                        targetTransform = Camera.main.transform;
                        break;
                    case ObjectSpawnLocation.Target:

                        break;
                }

                spawnedObject.transform.LookAt(new Vector3(targetTransform.position.x, spawnedObject.transform.position.y, targetTransform.position.z));
            }

            context.SetRuntimeObject(action.RuntimeKey, spawnedObject);
        }
    }

}