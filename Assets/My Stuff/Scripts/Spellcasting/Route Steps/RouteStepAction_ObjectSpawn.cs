using Alchemy.Inspector;
using UnityEngine;

namespace AgeOfEnlightenment.Spellcasting
{


    public enum ObjectSpawnLocation
    {
        Cast_Origin,
        Caster,
        Target,
        Runtime_Object,
        TargetVisual
    }
    public enum ObjectSpawnOffset
    {
        None,
        Front,
        Behind,
        Above,
        Global_Above,
        Below,
        Global_Below,
        Left,
        Right
    }
    public partial class RouteStepAction
	{
        [Header("Runtime Object Settings")]
        //This is so that if I want certain parts of a spell to spawn more objects or anything, I have a way to have them affect the other's without passing an actual reference
        //An action can spawn something tagged as "Target" and then if other steps need to change or destroy it they just need to ask for "Target"
        [ShowIf("gameObjectType")] [SerializeField] ObjectSpawnLocation _objectSpawnLocation;
        
        [ShowIf("gameObjectType")] [SerializeField] ObjectSpawnOffset _objectSpawnOffset;
        [SerializeField] float _offsetAmount;
        [ShowIf("gameObjectType")] [SerializeField] bool _groundedSpawn;
        [ShowIf("_groundedSpawn")][SerializeField] LayerMask _groundLayers;

        [ShowIf("gameObjectType")] [SerializeField] bool _childOfSpawnpoint;
        [ShowIf("gameObjectType")] [SerializeField] float _spawnSize = 1;
        [ShowIf("gameObjectType")] [SerializeField] int _spawnLayer;

        [SerializeField] bool _rotateTowardsSpawnPoint;


        public ObjectSpawnLocation SpawnLocation => _objectSpawnLocation;

        public bool ChildOfSpawnpoint => _childOfSpawnpoint;
        public float SpawnSize => _spawnSize;
        public int SpawnLayer => _spawnLayer;


        public ObjectSpawnOffset ObjectSpawnOffset => _objectSpawnOffset;
        public float OffsetAmount => _offsetAmount;
        public bool GroundedSpawn  => _groundedSpawn;

        public LayerMask GroundLayers  => _groundLayers;

        public bool RotateTowardsSpawnPoint => _rotateTowardsSpawnPoint;
    }

}