namespace AgeOfEnlightenment.Spellcasting
{
	using UnityEngine;
    public enum SummonedObjectAction
    {
        Initialize,
        Start_Timer,
        Pause_Timer,
        Reset_Timer,
        Activate
    }

    public partial class RouteStepAction
	{
		[SerializeField] SummonedObjectAction _summonedObjectAction;
		[SerializeField] float _summonedObjectLifetime;

		public SummonedObjectAction SummonedObjectAction => _summonedObjectAction;

        public float SummonedObjectLifetime => _summonedObjectLifetime;
    }

}