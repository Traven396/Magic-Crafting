namespace AgeOfEnlightenment.Spellcasting
{
	using UnityEngine;

	public enum SummonedObjectAction
	{
		Activate,
		Start_Timer,
		Pause_Timer,
		Reset_Timer
	}
	public partial class RouteStepAction
	{
		[SerializeField] SummonedObjectAction _summonedObjectAction;
		[SerializeField] float _summonedObjectLifetime;

		public SummonedObjectAction SummonedObjectAction => _summonedObjectAction;

        public float SummonedObjectLifetime => _summonedObjectLifetime;
    }

}