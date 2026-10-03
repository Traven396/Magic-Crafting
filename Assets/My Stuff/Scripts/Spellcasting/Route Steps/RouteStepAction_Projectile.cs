namespace AgeOfEnlightenment.Spellcasting
{
    using Alchemy.Inspector;
    using System.Collections.Generic;
    using UnityEngine;

    public partial class RouteStepAction
    {
        bool projectileType => _type == RouteStepActionType.LaunchProjectile || _type == RouteStepActionType.LaunchProjectileBurst;
        bool burstType => _type == RouteStepActionType.LaunchProjectileBurst;

        [Header("Projectile Settings")]
        [ShowIf("projectileType")][SerializeField] SpellShootDirection _shootDirection;
        [ShowIf("projectileType")][SerializeField] float _projectileSpeed = 5f;
        [ShowIf("projectileType")][SerializeField] float _projectileLifetime = 10f;

        [ShowIf("projectileType")][SerializeField] bool _targetedProjectile;
        [ShowIf("_targetedProjectile")][SerializeField] TargetingSettings _targetSettings;



        [ListViewSettings(ShowFoldoutHeader = false, ShowBoundCollectionSize = false)]
        [Header("Projectile Modifiers")]
        [ShowIf("projectileType")][SerializeReference] List<SpellProjectileBehaviourModifier> _projectileModifiers = new();

        [ListViewSettings(ShowFoldoutHeader = false, ShowBoundCollectionSize = false)]
        [Space(5f)]
        [Header("Projectile Callbacks")]
        [ShowIf("projectileType")][SerializeReference] List<SpellProjectileCallbackAction> _projectileCallbacks = new();

        [Header("Burst Settings")]
        [ShowIf("burstType")][SerializeField] int _projectileCount;
        [ShowIf("burstType")][SerializeField] float _burstSpread;




        public SpellShootDirection ShootDirection => _shootDirection;
        public float ProjectileSpeed => _projectileSpeed;
        public float ProjectileLifetime => _projectileLifetime;
        public bool TargetedProjectile => _targetedProjectile;
        public TargetingSettings TargetSettings => _targetSettings;

        public List<SpellProjectileBehaviourModifier> ProjectileModifiers => _projectileModifiers;
        public List<SpellProjectileCallbackAction> ProjectileCallbacks => _projectileCallbacks;



        public int ProjectileCount => _projectileCount;
        public float BurstSpread => _burstSpread;
    }

}